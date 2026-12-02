using ww2_book_project;
using ww2_book_project.models;
using Xunit;

namespace WW2_Battle_Encyclopedia.Test;

/// <summary>
/// Unit tests verifying query normalization and interactive answer formatting
/// in <see cref="BattleExtensions"/>.
/// </summary>
public class BattleExtensionsTests
{
    /// <summary>
    /// Verifies that <see cref="BattleExtensions.NormalizeQuery"/> trims whitespace,
    /// lowercases text, and returns <see cref="string.Empty"/> for blank inputs.
    /// </summary>
    /// <param name="input">The raw user input string.</param>
    /// <param name="expected">The expected normalized lowercase query string.</param>
    [Theory]
    [InlineData("  Case Blue  ", "case blue")]
    [InlineData("D-DAY", "d-day")]
    [InlineData("   ", "")]
    [InlineData("", "")]
    public void NormalizeQuery_TrimsAndLowercasesInput(string input, string expected)
    {
        // Act
        string actual = input.NormalizeQuery();

        // Assert
        Assert.Equal(expected, actual);

        RenderDecoratedReport(
            nameof(NormalizeQuery_TrimsAndLowercasesInput),
            passed: true,
            details: $"* Normalized '{input}' -> '{actual}'.",
            ConsoleColor.Green
        );
    }

    /// <summary>
    /// Verifies that <see cref="BattleExtensions.FormatAnswer"/> formats every standard
    /// <see cref="BattleQuestionOption"/> accurately for a populated <see cref="BattleInfo"/> record.
    /// </summary>
    [Fact]
    public void FormatAnswer_PopulatedBattle_FormatsAllOptionsAccurately()
    {
        // Arrange
        var battle = new BattleInfo(
            Title: "Battle of Stalingrad",
            Date: "23 August 1942 – 2 February 1943",
            Front: "Eastern Front",
            Belligerents: "Axis vs. Soviet Union",
            Strength: "1,000,000 vs. 1,143,000",
            Casualties: "800,000 vs. 1,129,000",
            Result: "Decisive Soviet victory",
            Commanders: new List<CommanderProfile>
            {
                new("Georgy Zhukov", "Soviet Union", "Marshal of the Soviet Union.")
            },
            NextMajorBattleTitle: "Battle of Kursk",
            IsFromCache: false
        );

        // Act & Assert
        Assert.Equal("Belligerents: Axis vs. Soviet Union", battle.FormatAnswer(BattleQuestionOption.Belligerents));
        Assert.Equal("Date: 23 August 1942 – 2 February 1943", battle.FormatAnswer(BattleQuestionOption.Date));
        Assert.Equal("Strength: 1,000,000 vs. 1,143,000", battle.FormatAnswer(BattleQuestionOption.Strength));
        Assert.Equal("Front / Location: Eastern Front", battle.FormatAnswer(BattleQuestionOption.Front));
        Assert.Equal("Casualties: 800,000 vs. 1,129,000", battle.FormatAnswer(BattleQuestionOption.Casualties));
        Assert.Equal("Result: Decisive Soviet victory", battle.FormatAnswer(BattleQuestionOption.Result));
        Assert.Contains("Georgy Zhukov (Soviet Union): Marshal of the Soviet Union.", battle.FormatAnswer(BattleQuestionOption.Commanders));
        Assert.Equal("Next Major Battle: Battle of Kursk", battle.FormatAnswer(BattleQuestionOption.NextMajorBattle));
        Assert.Equal("Returning to battle search...", battle.FormatAnswer(BattleQuestionOption.BackToSearch));

        RenderDecoratedReport(
            nameof(FormatAnswer_PopulatedBattle_FormatsAllOptionsAccurately),
            passed: true,
            details: "* All 9 BattleQuestionOption outputs verified for Battle of Stalingrad.",
            ConsoleColor.Cyan
        );
    }

    /// <summary>
    /// Verifies that <see cref="BattleExtensions.FormatAnswer"/> returns clear fallback English messages
    /// when a battle has no listed commanders or no sequel battle title.
    /// </summary>
    [Fact]
    public void FormatAnswer_EmptyCommandersAndMissingNextBattle_ReturnsFallbackMessages()
    {
        // Arrange
        var battle = new BattleInfo(
            Title: "Case Blue",
            Date: "28 June – 24 November 1942",
            Front: "Southern Russia",
            Belligerents: "Axis vs. Soviet Union",
            Strength: "Not specified",
            Casualties: "Not specified",
            Result: "Soviet victory",
            Commanders: new List<CommanderProfile>(),
            NextMajorBattleTitle: null,
            IsFromCache: true
        );

        // Act
        string commandersAnswer = battle.FormatAnswer(BattleQuestionOption.Commanders);
        string nextBattleAnswer = battle.FormatAnswer(BattleQuestionOption.NextMajorBattle);

        // Assert
        Assert.Equal("Commanders & Leaders: No commanders listed in the source.", commandersAnswer);
        Assert.Equal("Next Major Battle: No direct sequel battle specified.", nextBattleAnswer);

        RenderDecoratedReport(
            nameof(FormatAnswer_EmptyCommandersAndMissingNextBattle_ReturnsFallbackMessages),
            passed: true,
            details: "* Fallback messages verified for missing commanders and next battle.",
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
