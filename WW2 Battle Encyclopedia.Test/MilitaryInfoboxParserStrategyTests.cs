using ww2_book_project.services.parsing;
using Xunit;

namespace WW2_Battle_Encyclopedia.Test;

/// <summary>
/// Unit tests verifying World War II infobox detection and field extraction
/// in <see cref="MilitaryInfoboxParserStrategy"/>.
/// </summary>
public class MilitaryInfoboxParserStrategyTests
{
    private readonly MilitaryInfoboxParserStrategy _strategy = new();

    /// <summary>
    /// Verifies that a standard World War II <c>{{Infobox military conflict}}</c> block
    /// is recognized and its date, location, belligerents, strength, casualties, and commanders are cleanly parsed.
    /// </summary>
    [Fact]
    public void Parse_ValidWw2Infobox_ExtractsAndCleansFieldsAccurately()
    {
        // Arrange
        string sampleWikiText = """
            {{Infobox military conflict
            | conflict    = Normandy landings
            | part_of     = [[Operation Overlord]] during [[World War II]]
            | date        = {{Date and age|6 June 1944}}
            | location    = [[Normandy]], France
            | combatant1  = {{flagcountry|United States}}
            | combatant2  = {{flagcountry|Nazi Germany}}
            | strength1   = 180,000 soldiers
            | strength2   = 50,350 soldiers
            | casualties1 = 4,414 {{KIA}}
            | casualties2 = 9,000 casualties
            | result      = Allied victory
            | commander1  = {{nowrap|{{flagicon|US}} [[Dwight D. Eisenhower]]}}
            | commander2  = {{flagicon|Nazi Germany}} [[Erwin Rommel]]
            }}
            """;

        // Act
        bool canParse = _strategy.CanParse(sampleWikiText);
        ParsedBattleData? result = _strategy.Parse(sampleWikiText);

        // Assert
        Assert.True(canParse);
        Assert.NotNull(result);
        Assert.Equal("6 June 1944", result.Date);
        Assert.Equal("Normandy, France", result.Front);
        Assert.Equal("United States", result.Side1);
        Assert.Equal("Nazi Germany", result.Side2);
        Assert.Contains("180,000 soldiers", result.Strength);
        Assert.Contains("4,414 killed in action", result.Casualties);
        Assert.Contains("Dwight D. Eisenhower", result.Side1Commanders);
        Assert.Contains("Erwin Rommel", result.Side2Commanders);

        RenderDecoratedReport(
            nameof(Parse_ValidWw2Infobox_ExtractsAndCleansFieldsAccurately),
            passed: true,
            details: $"* Date: {result.Date} | Belligerents: {result.Side1} vs. {result.Side2} | Commander: {result.Side1Commanders[0]}",
            ConsoleColor.Green
        );
    }

    /// <summary>
    /// Verifies that a realistic Case Blue infobox containing <c>{{plainlist}}</c>, footnotes (<c>{{efn}}</c>, <c>{{sfn}}</c>),
    /// and age templates is parsed accurately with top commanders capped at three per side.
    /// </summary>
    [Fact]
    public void Parse_CaseBlueInfobox_CleansPlainlistFootnotesAndCapsCommanders()
    {
        // Arrange
        string caseBlueWikiText = """
            {{Infobox military conflict
            | conflict    = Case Blue
            | part_of     = the [[Eastern Front (World War II)|Eastern Front]] of [[World War II]]
            | date        = 28 June – 24 November 1942<br />({{Age in years, months, weeks and days|month1=06|day1=28|year1=1942|month2=11|day2=24|year2=1942}})
            | location    = [[Voronezh]], [[Rostov-on-Don|Rostov]] to [[Stalingrad]], [[Soviet Union]]
            | result      = Soviet victory
            | combatant1  = {{plainlist|
            * '''{{flagcountry|Nazi Germany}}'''
            * {{flagcountry|Kingdom of Romania}}{{sfn|Holt|2009|p=47}}
            * {{flagcountry|Independent State of Croatia|name=Croatia}}{{efn|Around 6,000 men served}}
            }}
            | combatant2  = '''{{flag|Soviet Union|1936|name=Soviet Union}}'''
            | commander1  = {{nowrap|{{flagdeco|Nazi Germany}} '''[[Adolf Hitler]]'''<br>{{flagdeco|Nazi Germany}} '''[[Franz Halder]]'''<br>{{flagdeco|Nazi Germany}} '''[[Kurt Zeitzler]]'''{{efn|Replaced Halder}}<br>{{flagdeco|Nazi Germany}} [[Fedor von Bock]]}}
            | commander2  = {{flagdeco|Soviet Union}} [[Joseph Stalin]]<br>{{flagdeco|Soviet Union}} [[Georgy Zhukov]]
            }}
            """;

        // Act
        bool canParse = _strategy.CanParse(caseBlueWikiText);
        ParsedBattleData? result = _strategy.Parse(caseBlueWikiText);

        // Assert
        Assert.True(canParse);
        Assert.NotNull(result);
        Assert.Equal("28 June – 24 November 1942", result.Date);
        Assert.Equal("Voronezh, Rostov to Stalingrad, Soviet Union", result.Front);
        Assert.Equal("Soviet victory", result.Result);
        Assert.Contains("Nazi Germany", result.Side1);
        Assert.Contains("Kingdom of Romania", result.Side1);
        Assert.Equal("Soviet Union", result.Side2);
        Assert.Equal(3, result.Side1Commanders.Count);
        Assert.Equal(new[] { "Adolf Hitler", "Franz Halder", "Kurt Zeitzler" }, result.Side1Commanders);
        Assert.Equal(new[] { "Joseph Stalin", "Georgy Zhukov" }, result.Side2Commanders);

        RenderDecoratedReport(
            nameof(Parse_CaseBlueInfobox_CleansPlainlistFootnotesAndCapsCommanders),
            passed: true,
            details: $"* Case Blue parsed: {result.Date} | Result: {result.Result} | Side1 commanders capped at {result.Side1Commanders.Count}.",
            ConsoleColor.Green
        );
    }

    /// <summary>
    /// Verifies that multi-phase battle sub-fields (such as <c>combatant1a</c> and <c>combatant1b</c>)
    /// are merged into a single comma-separated value without duplicates.
    /// </summary>
    [Fact]
    public void Parse_MultiPhaseInfobox_JoinsDistinctSubfields()
    {
        // Arrange
        string multiPhaseWikiText = """
            {{Infobox military conflict
            | conflict    = Battle of France
            | partof      = [[World War II]]
            | date        = 10 May – 25 June 1940
            | place       = France and the Low Countries
            | combatant1a = {{flagcountry|Nazi Germany}}
            | combatant1b = {{flagcountry|Kingdom of Italy}}
            | combatant2a = {{flagcountry|French Third Republic}}
            | combatant2b = {{flagcountry|United Kingdom}}
            | result      = Axis victory
            | next        = Battle of Britain
            }}
            """;

        // Act
        ParsedBattleData? result = _strategy.Parse(multiPhaseWikiText);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Nazi Germany, Kingdom of Italy", result.Side1);
        Assert.Equal("French Third Republic, United Kingdom", result.Side2);
        Assert.Equal("Battle of Britain", result.NextMajorBattleTitle);

        RenderDecoratedReport(
            nameof(Parse_MultiPhaseInfobox_JoinsDistinctSubfields),
            passed: true,
            details: $"* Multi-phase combatants joined: {result.Side1} vs. {result.Side2} | Next: {result.NextMajorBattleTitle}",
            ConsoleColor.Yellow
        );
    }

    /// <summary>
    /// Verifies that a World War I conflict infobox is rejected by <see cref="MilitaryInfoboxParserStrategy.CanParse"/>.
    /// </summary>
    [Fact]
    public void CanParse_WorldWarOneBattle_ReturnsFalse()
    {
        // Arrange
        string ww1WikiText = """
            {{Infobox military conflict
            | conflict = Battle of the Somme
            | partof   = [[Western Front (World War I)|Western Front]] of [[World War I]]
            }}
            """;

        // Act
        bool canParse = _strategy.CanParse(ww1WikiText);

        // Assert
        Assert.False(canParse);

        RenderDecoratedReport(
            nameof(CanParse_WorldWarOneBattle_ReturnsFalse),
            passed: true,
            details: "* Correctly rejected non-WW2 conflict (Battle of the Somme).",
            ConsoleColor.Cyan
        );
    }

    /// <summary>
    /// Verifies that an article without any <c>{{Infobox military conflict}}</c> template
    /// returns <see langword="false"/> from <see cref="MilitaryInfoboxParserStrategy.CanParse"/>
    /// and <see langword="null"/> from <see cref="MilitaryInfoboxParserStrategy.Parse"/>.
    /// </summary>
    [Fact]
    public void Parse_ArticleWithoutMilitaryInfobox_ReturnsNull()
    {
        // Arrange
        string plainArticle = "World War II was a global conflict from 1939 to 1945.";

        // Act
        bool canParse = _strategy.CanParse(plainArticle);
        ParsedBattleData? result = _strategy.Parse(plainArticle);

        // Assert
        Assert.False(canParse);
        Assert.Null(result);

        RenderDecoratedReport(
            nameof(Parse_ArticleWithoutMilitaryInfobox_ReturnsNull),
            passed: true,
            details: "* Plain article without infobox safely returned null.",
            ConsoleColor.Magenta
        );
    }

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