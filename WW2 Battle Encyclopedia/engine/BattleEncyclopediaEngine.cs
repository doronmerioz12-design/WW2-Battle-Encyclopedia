using ww2_book_project.data;
using ww2_book_project.models;
using ww2_book_project.services;

namespace ww2_book_project;

/// <summary>
/// Orchestrates the WW2 Battle Encyclopedia application by coordinating cache-aside lookups
/// between the local SQLite repository and the Wikipedia API client, and driving the interactive console UI.
/// </summary>
public class BattleEncyclopediaEngine
{
    private readonly IBattleRepository _battleRepository;
    private readonly IWikipediaBattleClient _wikipediaBattleClient;

    /// <summary>
    /// Initializes a new instance of the <see cref="BattleEncyclopediaEngine"/> class.
    /// </summary>
    /// <param name="battleRepository">The repository responsible for local SQLite caching.</param>
    /// <param name="wikipediaBattleClient">The client responsible for fetching and parsing battles from Wikipedia.</param>
    public BattleEncyclopediaEngine(
        IBattleRepository battleRepository,
        IWikipediaBattleClient wikipediaBattleClient)
    {
        _battleRepository = battleRepository;
        _wikipediaBattleClient = wikipediaBattleClient;
    }

    /// <summary>
    /// Loads a World War II battle using the Cache-Aside pattern: checks the local repository first,
    /// and on a cache miss fetches from Wikipedia and persists the result locally.
    /// </summary>
    /// <param name="userQuery">The raw battle name or search query provided by the user.</param>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during asynchronous operations.</param>
    /// <returns>
    /// A populated <see cref="BattleInfo"/> record if found in the cache or on Wikipedia;
    /// otherwise, <see langword="null"/>.
    /// </returns>
    public async Task<BattleInfo?> LoadBattleAsync(string userQuery, CancellationToken ct = default)
    {
        string normalized = userQuery.NormalizeQuery();
        if (string.IsNullOrWhiteSpace(normalized))
            return null;

        BattleInfo? cached = await _battleRepository.GetBattleByNameAsync(normalized, ct);
        if (cached is not null)
            return cached;

        BattleInfo? fetched = await _wikipediaBattleClient.FetchBattleAsync(userQuery, ct);
        if (fetched is null)
            return null;

        await _battleRepository.SaveBattleAsync(fetched, normalized, ct);
        return fetched;
    }

    /// <summary>
    /// Runs the main interactive console loop allowing users to search for battles,
    /// list cached entries, and query specific battle details.
    /// </summary>
    /// <param name="ct">A <see cref="CancellationToken"/> used to gracefully terminate the loop.</param>
    /// <returns>A task representing the asynchronous interactive session.</returns>
    public async Task RunInteractiveLoopAsync(CancellationToken ct = default)
    {
        Console.WriteLine("=== WW2 Battle Encyclopedia ===");

        while (!ct.IsCancellationRequested)
        {
            Console.WriteLine("\nEnter a WW2 battle name (or type 'list' for cached battles, 'exit' to quit):");
            Console.Write("> ");
            string? input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
                continue;

            if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Goodbye!");
                break;
            }

            if (input.Equals("list", StringComparison.OrdinalIgnoreCase))
            {
                List<string> cachedTitles = await _battleRepository.GetCachedBattleTitlesAsync(ct);
                if (cachedTitles.Count == 0)
                {
                    Console.WriteLine("No battles cached in the local database yet.");
                }
                else
                {
                    Console.WriteLine("Cached battles:");
                    foreach (string title in cachedTitles)
                        Console.WriteLine($" - {title}");
                }
                continue;
            }

            Console.WriteLine("Searching...");
            BattleInfo? currentBattle;
            try
            {
                currentBattle = await LoadBattleAsync(input, ct);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Operation canceled.");
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading battle: {ex.Message}");
                continue;
            }

            if (currentBattle is null)
            {
                Console.WriteLine("Battle not found or is not a recognized World War II conflict.");
                continue;
            }

            while (!ct.IsCancellationRequested && currentBattle is not null)
            {
                string sourceLabel = currentBattle.IsFromCache ? "DB Cache" : "Wikipedia API";
                Console.WriteLine($"\n--- {currentBattle.Title} ---");
                PrintMenu();
                Console.Write("Select an option (1-9): ");

                string? choiceInput = Console.ReadLine();
                if (!Enum.TryParse<BattleQuestionOption>(choiceInput, out var option) || !Enum.IsDefined(option))
                {
                    Console.WriteLine("Invalid choice. Please enter a number between 1 and 9.");
                    continue;
                }

                string answer = currentBattle.FormatAnswer(option);
                ConsoleColor boxColor = option == BattleQuestionOption.BackToSearch
                    ? ConsoleColor.Yellow
                    : ConsoleColor.Green;

                PrintBoxedAnswer(answer, boxColor);

                if (option == BattleQuestionOption.BackToSearch)
                {
                    break;
                }

                if (option == BattleQuestionOption.NextMajorBattle
                    && !string.IsNullOrWhiteSpace(currentBattle.NextMajorBattleTitle))
                {
                    Console.WriteLine($"Loading next major battle: {currentBattle.NextMajorBattleTitle}...");
                    currentBattle = await LoadBattleAsync(currentBattle.NextMajorBattleTitle, ct);
                }
            }
        }
    }

    /// <summary>
    /// Prints the interactive battle query options to the console.
    /// </summary>
    private static void PrintMenu()
    {
        Console.WriteLine("1. Belligerents");
        Console.WriteLine("2. Date");
        Console.WriteLine("3. Strength");
        Console.WriteLine("4. Front / Location");
        Console.WriteLine("5. Casualties");
        Console.WriteLine("6. Result");
        Console.WriteLine("7. Commanders & Leaders");
        Console.WriteLine("8. Next Major Battle");
        Console.WriteLine("9. Back to Search");
    }

    /// <summary>
    /// Prints the formatted answer surrounded by a colored, word-wrapped asterisk box.
    /// </summary>
    /// <param name="answer">The multi-line plain-text answer to wrap and display.</param>
    /// <param name="color">The foreground console color used to draw the box and its text.</param>
    private static void PrintBoxedAnswer(string answer, ConsoleColor color = ConsoleColor.Cyan)
    {
        int maxBoxContentWidth = Math.Clamp((Console.IsOutputRedirected ? 90 : Console.WindowWidth) - 6, 40, 90);
        var wrappedLines = new List<string>();

        foreach (string rawLine in answer.Split('\n'))
        {
            string clean = rawLine.TrimEnd('\r');
            if (clean.Length <= maxBoxContentWidth)
            {
                wrappedLines.Add(clean);
                continue;
            }

            var words = clean.Split(' ');
            string current = "";
            foreach (string word in words)
            {
                if (current.Length + word.Length + 1 > maxBoxContentWidth && current.Length > 0)
                {
                    wrappedLines.Add(current);
                    current = word;
                }
                else
                {
                    current = current.Length == 0 ? word : $"{current} {word}";
                }
            }
            if (current.Length > 0)
                wrappedLines.Add(current);
        }

        int boxWidth = wrappedLines.Max(l => l.Length);
        string border = new string('*', boxWidth + 4);

        Console.ForegroundColor = color;
        Console.WriteLine();
        Console.WriteLine(border);
        foreach (string line in wrappedLines)
        {
            Console.WriteLine($"* {line.PadRight(boxWidth)} *");
        }
        Console.WriteLine(border);
        Console.ResetColor();
    }
}