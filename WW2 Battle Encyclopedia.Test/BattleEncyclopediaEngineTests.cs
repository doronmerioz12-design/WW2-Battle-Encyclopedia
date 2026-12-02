using Moq;
using ww2_book_project;
using ww2_book_project.data;
using ww2_book_project.models;
using ww2_book_project.services;
using Xunit;

namespace WW2_Battle_Encyclopedia.Test;

/// <summary>
/// Unit tests verifying the Cache-Aside orchestration and query normalization behavior
/// of <see cref="BattleEncyclopediaEngine"/> using mocked repository and Wikipedia client dependencies.
/// </summary>
public class BattleEncyclopediaEngineTests
{
    private readonly Mock<IBattleRepository> _mockRepo;
    private readonly Mock<IWikipediaBattleClient> _mockWikiClient;
    private readonly BattleEncyclopediaEngine _engine;

    /// <summary>
    /// Initializes a new instance of the <see cref="BattleEncyclopediaEngineTests"/> class
    /// with fresh Moq stubs for <see cref="IBattleRepository"/> and <see cref="IWikipediaBattleClient"/>.
    /// </summary>
    public BattleEncyclopediaEngineTests()
    {
        _mockRepo = new Mock<IBattleRepository>();
        _mockWikiClient = new Mock<IWikipediaBattleClient>();
        _engine = new BattleEncyclopediaEngine(_mockRepo.Object, _mockWikiClient.Object);
    }

    /// <summary>
    /// Verifies that when a battle is found in the local cache, <see cref="BattleEncyclopediaEngine.LoadBattleAsync"/>
    /// returns the cached record immediately without invoking the Wikipedia API client.
    /// </summary>
    [Fact]
    public async Task LoadBattleAsync_WhenFoundInCache_ReturnsCachedAndSkipsApiCall()
    {
        // Arrange
        var cachedBattle = CreateDummyBattle("Battle of Midway", isFromCache: true);
        _mockRepo
            .Setup(r => r.GetBattleByNameAsync("midway", It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedBattle);

        // Act
        BattleInfo? result = await _engine.LoadBattleAsync("  MIDWAY  ");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Battle of Midway", result.Title);
        Assert.True(result.IsFromCache);

        _mockWikiClient.Verify(
            w => w.FetchBattleAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

        RenderDecoratedReport(
            nameof(LoadBattleAsync_WhenFoundInCache_ReturnsCachedAndSkipsApiCall),
            passed: true,
            details: $"* Cache hit verified for '{result.Title}' (0 Wikipedia API calls made).",
            ConsoleColor.Green
        );
    }

    /// <summary>
    /// Verifies that on a cache miss, <see cref="BattleEncyclopediaEngine.LoadBattleAsync"/>
    /// fetches the battle from Wikipedia and saves it to the local repository under the normalized query key.
    /// </summary>
    [Fact]
    public async Task LoadBattleAsync_WhenCacheMiss_FetchesFromWikiAndSavesToRepo()
    {
        // Arrange
        _mockRepo
            .Setup(r => r.GetBattleByNameAsync("kursk", It.IsAny<CancellationToken>()))
            .ReturnsAsync((BattleInfo?)null);

        var apiBattle = CreateDummyBattle("Battle of Kursk", isFromCache: false);
        _mockWikiClient
            .Setup(w => w.FetchBattleAsync("Kursk", It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiBattle);

        // Act
        BattleInfo? result = await _engine.LoadBattleAsync("Kursk");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Battle of Kursk", result.Title);
        Assert.False(result.IsFromCache);

        _mockRepo.Verify(
            r => r.SaveBattleAsync(apiBattle, "kursk", It.IsAny<CancellationToken>()),
            Times.Once);

        RenderDecoratedReport(
            nameof(LoadBattleAsync_WhenCacheMiss_FetchesFromWikiAndSavesToRepo),
            passed: true,
            details: $"* Cache miss verified for '{result.Title}' -> fetched from API and saved to DB.",
            ConsoleColor.Yellow
        );
    }

    /// <summary>
    /// Verifies that when both the cache and Wikipedia fail to find a battle,
    /// <see cref="BattleEncyclopediaEngine.LoadBattleAsync"/> returns <see langword="null"/>
    /// and never attempts to save an empty record to the repository.
    /// </summary>
    [Fact]
    public async Task LoadBattleAsync_WhenCacheMissAndWikiReturnsNull_DoesNotSaveToRepo()
    {
        // Arrange
        _mockRepo
            .Setup(r => r.GetBattleByNameAsync("unknown conflict", It.IsAny<CancellationToken>()))
            .ReturnsAsync((BattleInfo?)null);
        _mockWikiClient
            .Setup(w => w.FetchBattleAsync("Unknown Conflict", It.IsAny<CancellationToken>()))
            .ReturnsAsync((BattleInfo?)null);

        // Act
        BattleInfo? result = await _engine.LoadBattleAsync("Unknown Conflict");

        // Assert
        Assert.Null(result);
        _mockRepo.Verify(
            r => r.SaveBattleAsync(It.IsAny<BattleInfo>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

        RenderDecoratedReport(
            nameof(LoadBattleAsync_WhenCacheMissAndWikiReturnsNull_DoesNotSaveToRepo),
            passed: true,
            details: "* Missing battle returned null without writing to the database.",
            ConsoleColor.Cyan
        );
    }

    /// <summary>
    /// Verifies that mixed-case and whitespace-padded queries such as <c>"  CaSe BlUe  "</c>
    /// are normalized to lowercase before querying the repository and persisted under the normalized key.
    /// </summary>
    [Fact]
    public async Task LoadBattleAsync_WithMixedCaseQuery_NormalizesKeyForCacheAndSave()
    {
        // Arrange
        _mockRepo
            .Setup(r => r.GetBattleByNameAsync("case blue", It.IsAny<CancellationToken>()))
            .ReturnsAsync((BattleInfo?)null);

        var apiBattle = CreateDummyBattle("Case Blue", isFromCache: false);
        _mockWikiClient
            .Setup(w => w.FetchBattleAsync("  CaSe BlUe  ", It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiBattle);

        // Act
        BattleInfo? result = await _engine.LoadBattleAsync("  CaSe BlUe  ");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Case Blue", result.Title);
        _mockRepo.Verify(r => r.GetBattleByNameAsync("case blue", It.IsAny<CancellationToken>()), Times.Once);
        _mockRepo.Verify(r => r.SaveBattleAsync(apiBattle, "case blue", It.IsAny<CancellationToken>()), Times.Once);

        RenderDecoratedReport(
            nameof(LoadBattleAsync_WithMixedCaseQuery_NormalizesKeyForCacheAndSave),
            passed: true,
            details: "* Mixed-case query normalized to 'case blue' for both lookup and save.",
            ConsoleColor.Green
        );
    }

    /// <summary>
    /// Verifies that empty or whitespace-only queries return <see langword="null"/> immediately
    /// without invoking either the repository or the Wikipedia client.
    /// </summary>
    /// <param name="blankQuery">An empty or whitespace-only input string.</param>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task LoadBattleAsync_WhenQueryIsBlank_ReturnsNullImmediately(string blankQuery)
    {
        // Act
        BattleInfo? result = await _engine.LoadBattleAsync(blankQuery);

        // Assert
        Assert.Null(result);
        _mockRepo.VerifyNoOtherCalls();
        _mockWikiClient.VerifyNoOtherCalls();

        RenderDecoratedReport(
            nameof(LoadBattleAsync_WhenQueryIsBlank_ReturnsNullImmediately),
            passed: true,
            details: "* Blank query safely ignored without touching DB or Wikipedia API.",
            ConsoleColor.Magenta
        );
    }

    /// <summary>
    /// Creates a minimal <see cref="BattleInfo"/> test fixture with the specified title and cache flag.
    /// </summary>
    /// <param name="title">The battle title to assign.</param>
    /// <param name="isFromCache">Whether the fixture represents a cached record.</param>
    /// <returns>A populated <see cref="BattleInfo"/> instance for assertions.</returns>
    private static BattleInfo CreateDummyBattle(string title, bool isFromCache) =>
        new(
            Title: title,
            Date: "1942",
            Front: "Pacific",
            Belligerents: "US vs. Japan",
            Strength: "Equal",
            Casualties: "Heavy",
            Result: "Victory",
            Commanders: new List<CommanderProfile>(),
            NextMajorBattleTitle: null,
            IsFromCache: isFromCache
        );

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
}