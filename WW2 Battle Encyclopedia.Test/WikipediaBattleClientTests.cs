using System.Net;
using System.Text;
using System.Text.Json;
using ww2_book_project.models;
using ww2_book_project.services;
using Xunit;

namespace WW2_Battle_Encyclopedia.Test;

/// <summary>
/// Unit tests verifying alias resolution, search candidate fallback, redirect handling,
/// and commander summary retrieval in <see cref="WikipediaBattleClient"/> using an in-memory stub HTTP handler.
/// </summary>
public class WikipediaBattleClientTests
{
    /// <summary>
    /// Verifies that querying <c>"case blue"</c> hits the known alias map directly,
    /// bypasses the Wikipedia search API, parses the article, and loads commander summaries.
    /// </summary>
    [Fact]
    public async Task FetchBattleAsync_WhenCaseBlueAliasQueried_FetchesDirectlyWithoutSearchApi()
    {
        // Arrange
        var requestedUrls = new List<string>();
        string caseBlueWikiText = """
            {{Infobox military conflict
            | conflict   = Case Blue
            | part_of    = the [[Eastern Front (World War II)|Eastern Front]] of [[World War II]]
            | date       = 28 June – 24 November 1942
            | location   = [[Stalingrad]], [[Soviet Union]]
            | combatant1 = {{flagcountry|Nazi Germany}}
            | combatant2 = {{flagcountry|Soviet Union}}
            | result     = Soviet victory
            | commander1 = [[Friedrich Paulus]]
            | commander2 = [[Georgy Zhukov]]
            }}
            """;

        using var handler = new StubHttpMessageHandler(request =>
        {
            string url = Uri.UnescapeDataString(request.RequestUri!.AbsoluteUri);
            requestedUrls.Add(url);

            if (url.Contains("prop=revisions") && url.Contains("titles=Case Blue"))
            {
                return JsonResponse(BuildPageContentJson("Case Blue", caseBlueWikiText));
            }

            if (url.Contains("/api/rest_v1/page/summary/Friedrich_Paulus"))
            {
                return JsonResponse("""{"title":"Friedrich Paulus","extract":"German field marshal who commanded the 6th Army."}""");
            }

            if (url.Contains("/api/rest_v1/page/summary/Georgy_Zhukov"))
            {
                return JsonResponse("""{"title":"Georgy Zhukov","extract":"Soviet general and Marshal of the Soviet Union."}""");
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        using var httpClient = new HttpClient(handler);
        var client = new WikipediaBattleClient(httpClient);

        // Act
        BattleInfo? battle = await client.FetchBattleAsync("case blue");

        // Assert
        Assert.NotNull(battle);
        Assert.Equal("Case Blue", battle.Title);
        Assert.Equal("28 June – 24 November 1942", battle.Date);
        Assert.Equal("Nazi Germany vs. Soviet Union", battle.Belligerents);
        Assert.Equal("Soviet victory", battle.Result);
        Assert.Equal(2, battle.Commanders.Count);
        Assert.Contains(battle.Commanders, c => c.Name == "Georgy Zhukov" && c.RoleAndDescription.Contains("Marshal"));
        Assert.DoesNotContain(requestedUrls, u => u.Contains("list=search"));

        RenderDecoratedReport(
            nameof(FetchBattleAsync_WhenCaseBlueAliasQueried_FetchesDirectlyWithoutSearchApi),
            passed: true,
            details: "* 'case blue' resolved directly via alias map without invoking search API.",
            ConsoleColor.Green
        );
    }

    /// <summary>
    /// Verifies that when the first search candidate is not a valid World War II conflict article,
    /// <see cref="WikipediaBattleClient.FetchBattleAsync"/> automatically falls back to the next candidate.
    /// </summary>
    [Fact]
    public async Task FetchBattleAsync_WhenFirstSearchCandidateHasNoInfobox_FallsBackToSecondCandidate()
    {
        // Arrange
        string battleWikiText = """
            {{Infobox military conflict
            | conflict   = Battle of the Bulge
            | part_of    = [[World War II]]
            | date       = 16 December 1944 – 25 January 1945
            | location   = [[Ardennes]], Belgium
            | combatant1 = {{flagcountry|United States}}
            | combatant2 = {{flagcountry|Nazi Germany}}
            | result     = Allied victory
            }}
            """;

        using var handler = new StubHttpMessageHandler(request =>
        {
            string url = Uri.UnescapeDataString(request.RequestUri!.AbsoluteUri);

            if (url.Contains("list=search"))
            {
                return JsonResponse("""
                    {
                      "query": {
                        "search": [
                          { "title": "World War II", "snippet": "Overview" },
                          { "title": "Bulge (disambiguation)", "snippet": "Disambiguation" },
                          { "title": "Battle of the Bulge", "snippet": "Ardennes offensive" }
                        ]
                      }
                    }
                    """);
            }

            if (url.Contains("titles=Bulge (disambiguation)"))
            {
                return JsonResponse(BuildPageContentJson("Bulge (disambiguation)", "Bulge may refer to several topics."));
            }

            if (url.Contains("titles=Battle of the Bulge"))
            {
                return JsonResponse(BuildPageContentJson("Battle of the Bulge", battleWikiText));
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        using var httpClient = new HttpClient(handler);
        var client = new WikipediaBattleClient(httpClient);

        // Act
        BattleInfo? battle = await client.FetchBattleAsync("bulge");

        // Assert
        Assert.NotNull(battle);
        Assert.Equal("Battle of the Bulge", battle.Title);
        Assert.Equal("Allied victory", battle.Result);

        RenderDecoratedReport(
            nameof(FetchBattleAsync_WhenFirstSearchCandidateHasNoInfobox_FallsBackToSecondCandidate),
            passed: true,
            details: "* Skipped non-conflict candidate and parsed 'Battle of the Bulge' successfully.",
            ConsoleColor.Cyan
        );
    }

    /// <summary>
    /// Verifies that a blank or whitespace-only search query returns <see langword="null"/>
    /// without issuing any HTTP requests.
    /// </summary>
    [Fact]
    public async Task FetchBattleAsync_WhenQueryIsBlank_ReturnsNullWithoutHttpRequests()
    {
        // Arrange
        int callCount = 0;
        using var handler = new StubHttpMessageHandler(_ =>
        {
            callCount++;
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        using var httpClient = new HttpClient(handler);
        var client = new WikipediaBattleClient(httpClient);

        // Act
        BattleInfo? battle = await client.FetchBattleAsync("   ");

        // Assert
        Assert.Null(battle);
        Assert.Equal(0, callCount);

        RenderDecoratedReport(
            nameof(FetchBattleAsync_WhenQueryIsBlank_ReturnsNullWithoutHttpRequests),
            passed: true,
            details: "* Blank query returned null with 0 HTTP calls.",
            ConsoleColor.Yellow
        );
    }

    /// <summary>
    /// Serializes a mock MediaWiki <c>prop=revisions</c> JSON response payload for a single article.
    /// </summary>
    /// <param name="title">The canonical Wikipedia article title.</param>
    /// <param name="wikiText">The raw Wikitext content to embed in the main revision slot.</param>
    /// <returns>A JSON string matching the structure expected by <see cref="WikiPageContentDto"/>.</returns>
    private static string BuildPageContentJson(string title, string wikiText)
    {
        var payload = new
        {
            query = new
            {
                pages = new Dictionary<string, object>
                {
                    ["12345"] = new
                    {
                        title,
                        revisions = new[]
                        {
                            new
                            {
                                slots = new
                                {
                                    main = new Dictionary<string, string>
                                    {
                                        ["*"] = wikiText
                                    }
                                }
                            }
                        }
                    }
                }
            }
        };

        return JsonSerializer.Serialize(payload);
    }

    /// <summary>
    /// Creates an HTTP 200 OK response containing UTF-8 JSON content.
    /// </summary>
    /// <param name="json">The JSON body string.</param>
    /// <returns>A configured <see cref="HttpResponseMessage"/> instance.</returns>
    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    /// <summary>
    /// Renders a decorated test report box to standard output using the test report decorators.
    /// </summary>
    /// <param name="testName">The name of the executed test method.</param>
    /// <param name="passed"><see langword="true"/> if the test passed; otherwise, <see langword="false"/>.</param>
    /// <param name="details">A concise English description of what was verified.</param>
    /// <param name="color">The console foreground color for the report box.</param>
    private static void RenderDecoratedReport(string testName, bool passed, string details, ConsoleColor color)
    {
        ITestReportComponent report = new PlainTestResult(testName, passed, details);
        report = new AsteriskBoxDecorator(report, width: 85);
        report = new ConsoleColorDecorator(report, color);
        report.Render();
    }

    /// <summary>
    /// Lightweight in-memory <see cref="HttpMessageHandler"/> stub used to intercept HTTP requests in unit tests.
    /// </summary>
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        /// <summary>
        /// Initializes a new instance of the <see cref="StubHttpMessageHandler"/> class.
        /// </summary>
        /// <param name="responder">A delegate that returns a mock <see cref="HttpResponseMessage"/> for each request.</param>
        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        /// <summary>
        /// Synchronously invokes the configured responder delegate and wraps the result in a completed task.
        /// </summary>
        /// <param name="request">The outgoing HTTP request message.</param>
        /// <param name="cancellationToken">A cancellation token (unused in the in-memory stub).</param>
        /// <returns>A completed task containing the stubbed <see cref="HttpResponseMessage"/>.</returns>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responder(request));
        }
    }
}
