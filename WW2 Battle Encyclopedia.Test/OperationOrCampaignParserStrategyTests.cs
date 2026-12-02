using ww2_book_project.services.parsing;
using Xunit;

namespace WW2_Battle_Encyclopedia.Test;

/// <summary>
/// Unit tests verifying operation and campaign infobox parsing behavior
/// in <see cref="OperationOrCampaignParserStrategy"/>.
/// </summary>
public class OperationOrCampaignParserStrategyTests
{
    private readonly OperationOrCampaignParserStrategy _strategy = new();

    /// <summary>
    /// Verifies that a <c>{{Infobox military operation}}</c> template using alternative field names
    /// (<c>executed</c>, <c>theater</c>, <c>belligerents1</c>, <c>units1</c>, <c>losses1</c>, <c>outcome</c>, <c>leaders1</c>)
    /// is accurately parsed into <see cref="ParsedBattleData"/>.
    /// </summary>
    [Fact]
    public void Parse_MilitaryOperationInfobox_ExtractsAlternativeFieldsAccurately()
    {
        // Arrange
        string operationWikiText = """
            {{Infobox military operation
            | name          = Operation Overlord
            | part_of       = [[World War II]]
            | executed      = 6 June – 30 August 1944
            | theater       = [[Western Front (World War II)|Western Front]]
            | belligerents1 = {{ublist|{{flagcountry|United States}}|{{flagcountry|United Kingdom}}|{{flagcountry|Canada}}}}
            | belligerents2 = {{flagcountry|Nazi Germany}}
            | units1        = 2,052,299 personnel
            | units2        = 1,000,000 personnel
            | losses1       = 226,386 casualties
            | losses2       = 288,695–530,000 casualties
            | outcome       = Allied victory
            | leaders1      = {{flagicon|US}} [[Dwight D. Eisenhower]], {{flagicon|UK}} [[Bernard Montgomery]]
            | leaders2      = {{flagicon|Nazi Germany}} [[Gerd von Rundstedt]], {{flagicon|Nazi Germany}} [[Erwin Rommel]]
            }}
            """;

        // Act
        bool canParse = _strategy.CanParse(operationWikiText);
        ParsedBattleData? result = _strategy.Parse(operationWikiText);

        // Assert
        Assert.True(canParse);
        Assert.NotNull(result);
        Assert.Equal("6 June – 30 August 1944", result.Date);
        Assert.Equal("Western Front", result.Front);
        Assert.Equal("United States, United Kingdom, Canada", result.Side1);
        Assert.Equal("Nazi Germany", result.Side2);
        Assert.Contains("2,052,299 personnel", result.Strength);
        Assert.Contains("226,386 casualties", result.Casualties);
        Assert.Equal("Allied victory", result.Result);
        Assert.Contains("Dwight D. Eisenhower", result.Side1Commanders);
        Assert.Contains("Erwin Rommel", result.Side2Commanders);

        RenderDecoratedReport(
            nameof(Parse_MilitaryOperationInfobox_ExtractsAlternativeFieldsAccurately),
            passed: true,
            details: $"* Operation parsed: {result.Front} | {result.Side1} vs. {result.Side2} | Outcome: {result.Result}",
            ConsoleColor.Cyan
        );
    }

    /// <summary>
    /// Verifies that an infobox omitting an explicit "World War II" label is still accepted
    /// when the surrounding article body references World War II.
    /// </summary>
    [Fact]
    public void CanParse_ArticleMentioningWw2InBody_ReturnsTrue()
    {
        // Arrange: infobox without explicit "World War II" inside it, but mentioned in article body
        string wikiText = """
            {{Infobox military conflict
            | conflict = Case Blue
            | date     = 28 June – 24 November 1942
            }}
            Case Blue was the German Wehrmacht's plan for the 1942 strategic summer offensive in southern Russia during World War II.
            """;

        // Act
        bool canParse = _strategy.CanParse(wikiText);
        ParsedBattleData? result = _strategy.Parse(wikiText);

        // Assert
        Assert.True(canParse);
        Assert.NotNull(result);
        Assert.Equal("28 June – 24 November 1942", result.Date);

        RenderDecoratedReport(
            nameof(CanParse_ArticleMentioningWw2InBody_ReturnsTrue),
            passed: true,
            details: "* Fallback WW2 detection in article body verified successfully.",
            ConsoleColor.Green
        );
    }

    /// <summary>
    /// Verifies that a military conflict unrelated to World War II returns <see langword="null"/>
    /// when parsed by <see cref="OperationOrCampaignParserStrategy.Parse"/>.
    /// </summary>
    [Fact]
    public void Parse_NonWw2Conflict_ReturnsNull()
    {
        // Arrange
        string napoleonicWikiText = """
            {{Infobox military conflict
            | conflict = Battle of Waterloo
            | date     = 18 June 1815
            | result   = Coalition victory
            }}
            The Battle of Waterloo marked the end of the Napoleonic Wars.
            """;

        // Act
        ParsedBattleData? result = _strategy.Parse(napoleonicWikiText);

        // Assert
        Assert.Null(result);

        RenderDecoratedReport(
            nameof(Parse_NonWw2Conflict_ReturnsNull),
            passed: true,
            details: "* Non-WW2 conflict (Battle of Waterloo) correctly returned null.",
            ConsoleColor.Yellow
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