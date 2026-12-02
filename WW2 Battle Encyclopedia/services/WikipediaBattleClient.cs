using System.Text.Json;
using System.Text.RegularExpressions;
using ww2_book_project.models;
using ww2_book_project.services.parsing;

namespace ww2_book_project.services;

/// <summary>
/// Provides functionality to search, retrieve, and parse World War II battle details
/// and commander biographical summaries from Wikipedia's MediaWiki Action and REST APIs.
/// </summary>
public class WikipediaBattleClient : IWikipediaBattleClient
{
    /// <summary>
    /// Maps common historical nicknames, codenames, and alternative spellings (case-insensitive)
    /// directly to their canonical English Wikipedia article titles.
    /// </summary>
    private static readonly Dictionary<string, string> KnownAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["d-day"] = "Normandy landings",
        ["dday"] = "Normandy landings",
        ["d day"] = "Normandy landings",
        ["normandy"] = "Normandy landings",
        ["overlord"] = "Normandy landings",
        ["barbarossa"] = "Operation Barbarossa",
        ["barbarosa"] = "Operation Barbarossa",
        ["case blue"] = "Case Blue",
        ["fall blau"] = "Case Blue",
        ["case yellow"] = "Battle of France",
        ["fall gelb"] = "Battle of France",
        ["case white"] = "Invasion of Poland",
        ["fall weiss"] = "Invasion of Poland",
        ["market garden"] = "Operation Market Garden",
        ["pearl harbor"] = "Attack on Pearl Harbor",
        ["dunkirk"] = "Dunkirk evacuation",
        ["torch"] = "Operation Torch",
        ["bagration"] = "Operation Bagration"
    };

    private readonly HttpClient _httpClient;
    private readonly IReadOnlyList<IBattleParserStrategy> _parserStrategies;

    /// <summary>
    /// Initializes a new instance of the <see cref="WikipediaBattleClient"/> class
    /// with default parsing strategies and a configured <c>User-Agent</c> header required by Wikipedia APIs.
    /// </summary>
    /// <param name="httpClient">The <see cref="HttpClient"/> used to issue HTTP requests to Wikipedia.</param>
    /// <param name="parserStrategies">
    /// An optional sequence of <see cref="IBattleParserStrategy"/> implementations to use when parsing Wikitext.
    /// When omitted, defaults to <see cref="MilitaryInfoboxParserStrategy"/> followed by
    /// <see cref="OperationOrCampaignParserStrategy"/>.
    /// </param>
    public WikipediaBattleClient(HttpClient httpClient, IEnumerable<IBattleParserStrategy>? parserStrategies = null)
    {
        _httpClient = httpClient;

        if (_httpClient.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Ww2BattleEncyclopedia/1.0 (student-project)");
        }

        _parserStrategies = parserStrategies?.ToList() ?? new List<IBattleParserStrategy>
        {
            new MilitaryInfoboxParserStrategy(),
            new OperationOrCampaignParserStrategy()
        };
    }

    /// <summary>
    /// Asynchronously searches Wikipedia for a World War II battle matching the specified query,
    /// parses its military conflict infobox using the configured parsing strategies,
    /// and fetches biographical summaries for key commanders in parallel.
    /// </summary>
    /// <param name="searchQuery">The user-provided battle name, operation codename, or search phrase.</param>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe while waiting for network requests.</param>
    /// <returns>
    /// A populated <see cref="BattleInfo"/> record if a recognized World War II battle article is found and parsed;
    /// otherwise, <see langword="null"/>.
    /// </returns>
    public async Task<BattleInfo?> FetchBattleAsync(string searchQuery, CancellationToken ct = default)
    {
        string cleanQuery = searchQuery.Trim();
        if (string.IsNullOrWhiteSpace(cleanQuery))
            return null;

        // 1. Check known historical aliases/codenames for an exact Wikipedia article title
        if (KnownAliases.TryGetValue(cleanQuery, out string? aliasTitle))
        {
            BattleInfo? aliasResult = await TryFetchAndParseTitleAsync(aliasTitle, ct);
            if (aliasResult is not null)
                return aliasResult;
        }

        // 2. Search Wikipedia using the raw query first (so common words like "Case Blue" are not drowned out
        //    by "World War II"), then fall back to appending "World War II" for ambiguous names (e.g., "Bulge").
        var attemptedTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string[] searchPhrases = { cleanQuery, $"{cleanQuery} World War II" };

        foreach (string searchPhrase in searchPhrases)
        {
            List<string> candidates = await SearchCandidateTitlesAsync(searchPhrase, cleanQuery, ct);

            foreach (string candidateTitle in candidates.Take(3))
            {
                if (!attemptedTitles.Add(candidateTitle))
                    continue;

                BattleInfo? battle = await TryFetchAndParseTitleAsync(candidateTitle, ct);
                if (battle is not null)
                    return battle;
            }
        }

        return null;
    }

    /// <summary>
    /// Queries the MediaWiki Search API for candidate article titles, excludes overly broad war overview pages,
    /// and ranks results to prioritize exact battle matches.
    /// </summary>
    /// <param name="searchPhrase">The full search phrase sent to the MediaWiki <c>srsearch</c> parameter.</param>
    /// <param name="originalQuery">The user's trimmed query used for exact and partial title prioritization.</param>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe while awaiting the HTTP response.</param>
    /// <returns>An ordered list of candidate Wikipedia article titles.</returns>
    private async Task<List<string>> SearchCandidateTitlesAsync(string searchPhrase, string originalQuery, CancellationToken ct)
    {
        string query = Uri.EscapeDataString(searchPhrase);
        string searchUrl = $"https://en.wikipedia.org/w/api.php?action=query&list=search&srsearch={query}&srlimit=10&format=json";

        string searchJson = await _httpClient.GetStringAsync(searchUrl, ct);
        var searchDto = JsonSerializer.Deserialize<WikiSearchResponseDto>(searchJson);

        var results = searchDto?.Query?.Search;
        if (results is null || results.Count == 0)
            return new List<string>();

        // Exclude broad overview articles so queries do not accidentally match the entire war
        var filteredResults = results
            .Where(r => !r.Title.Equals("World War II", StringComparison.OrdinalIgnoreCase)
                     && !r.Title.Equals("Second World War", StringComparison.OrdinalIgnoreCase))
            .Select(r => r.Title)
            .ToList();

        if (filteredResults.Count == 0)
            return new List<string>();

        // Rank candidates: exact match, "Battle of <Query>", title containing query, then remaining API order
        return filteredResults
            .OrderBy(title =>
                title.Equals(originalQuery, StringComparison.OrdinalIgnoreCase) ? 0 :
                title.Equals($"Battle of {originalQuery}", StringComparison.OrdinalIgnoreCase) ? 1 :
                title.Contains(originalQuery, StringComparison.OrdinalIgnoreCase) ? 2 : 3)
            .ToList();
    }

    /// <summary>
    /// Fetches the raw Wikitext for a specific Wikipedia article title (automatically following redirects),
    /// attempts to parse it with the registered strategies, and enriches it with commander summaries.
    /// </summary>
    /// <param name="articleTitle">The Wikipedia article title to retrieve.</param>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during network operations.</param>
    /// <returns>
    /// A populated <see cref="BattleInfo"/> if the page exists and is parsed as a World War II conflict;
    /// otherwise, <see langword="null"/>.
    /// </returns>
    private async Task<BattleInfo?> TryFetchAndParseTitleAsync(string articleTitle, CancellationToken ct)
    {
        string contentUrl =
            $"https://en.wikipedia.org/w/api.php?action=query&prop=revisions&rvprop=content&rvslots=main&redirects=1&titles={Uri.EscapeDataString(articleTitle)}&format=json";

        string contentJson = await _httpClient.GetStringAsync(contentUrl, ct);
        var pageDto = JsonSerializer.Deserialize<WikiPageContentDto>(contentJson);

        WikiPageDetailDto? page = pageDto?.Query?.Pages.Values.FirstOrDefault();
        string? wikiText = page?.Revisions?.FirstOrDefault()?.Slots?.Main?.Content;
        if (string.IsNullOrWhiteSpace(wikiText))
            return null;

        // Select and execute the first matching parsing strategy
        IBattleParserStrategy? strategy = _parserStrategies.FirstOrDefault(s => s.CanParse(wikiText));
        ParsedBattleData? parsed = strategy?.Parse(wikiText);
        if (parsed is null)
            return null;

        string canonicalTitle = string.IsNullOrWhiteSpace(page?.Title) ? articleTitle : page.Title;
        List<CommanderProfile> commanders = await FetchCommandersAsync(parsed, ct);

        return new BattleInfo(
            Title: canonicalTitle,
            Date: parsed.Date,
            Front: parsed.Front,
            Belligerents: $"{parsed.Side1} vs. {parsed.Side2}",
            Strength: parsed.Strength,
            Casualties: parsed.Casualties,
            Result: parsed.Result,
            Commanders: commanders,
            NextMajorBattleTitle: parsed.NextMajorBattleTitle,
            IsFromCache: false
        );
    }

    /// <summary>
    /// Fetches biographical summaries for all extracted commanders from both belligerent sides in parallel.
    /// </summary>
    /// <param name="parsed">The parsed battle data containing commander names and side labels.</param>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during parallel REST requests.</param>
    /// <returns>A list of <see cref="CommanderProfile"/> records enriched with Wikipedia summaries.</returns>
    private async Task<List<CommanderProfile>> FetchCommandersAsync(ParsedBattleData parsed, CancellationToken ct)
    {
        var rawCommanders = new List<(string Name, string Side)>();

        foreach (string name in parsed.Side1Commanders)
            rawCommanders.Add((name, parsed.Side1));

        foreach (string name in parsed.Side2Commanders)
            rawCommanders.Add((name, parsed.Side2));

        var tasks = rawCommanders.Select(async cmd =>
        {
            string summary = await FetchCommanderSummaryAsync(cmd.Name, ct);
            return new CommanderProfile(cmd.Name, cmd.Side, summary);
        });

        CommanderProfile[] results = await Task.WhenAll(tasks);
        return results.ToList();
    }

    /// <summary>
    /// Retrieves a short plain-text biographical summary for a single commander from the Wikipedia REST Summary API.
    /// </summary>
    /// <param name="commanderName">The raw commander name (which may include military rank prefixes).</param>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during the HTTP request.</param>
    /// <returns>
    /// The Wikipedia extract text if available, or a fallback message when the summary cannot be retrieved.
    /// </returns>
    private async Task<string> FetchCommanderSummaryAsync(string commanderName, CancellationToken ct)
    {
        try
        {
            string cleanName = commanderName.Trim(' ', '*', '-');
            cleanName = Regex.Replace(
                cleanName,
                @"^(?:General|Lieutenant General|Major General|Brigadier General|Field Marshal|Fleet Admiral|Admiral|Vice Admiral|Rear Admiral|Colonel|Lieutenant Colonel|Major|Captain|First Lieutenant|Second Lieutenant|Marshal of the Soviet Union)\s+",
                "",
                RegexOptions.IgnoreCase).Trim();

            string encodedName = Uri.EscapeDataString(cleanName.Replace(' ', '_'));
            string url = $"https://en.wikipedia.org/api/rest_v1/page/summary/{encodedName}?redirect=true";
            string json = await _httpClient.GetStringAsync(url, ct);
            var dto = JsonSerializer.Deserialize<WikiSummaryDto>(json);
            return string.IsNullOrWhiteSpace(dto?.Extract) ? "No description available." : dto.Extract;
        }
        catch
        {
            return "Unable to load summary from Wikipedia.";
        }
    }
}