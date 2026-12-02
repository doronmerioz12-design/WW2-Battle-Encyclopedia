using ww2_book_project.services.parsing;
using Xunit;

namespace WW2_Battle_Encyclopedia.Test;

/// <summary>
/// Unit tests verifying template extraction, field reading, and markup sanitization
/// in <see cref="WikitextCleaner"/>.
/// </summary>
public class WikitextCleanerTests
{
    /// <summary>
    /// Verifies that <see cref="WikitextCleaner.ExtractTemplateBlock"/> extracts a balanced template
    /// containing deeply nested braces and skips earlier blocks that do not match the required keyword.
    /// </summary>
    [Fact]
    public void ExtractTemplateBlock_WithNestedBracesAndRequiredKeyword_ExtractsMatchingBlock()
    {
        // Arrange
        string wikiText = """
            {{Infobox military conflict
            | conflict = Battle of Waterloo
            | date = {{Date|18 June 1815}}
            }}
            {{Infobox military conflict
            | conflict = Battle of Kursk
            | part_of = [[World War II]]
            | date = {{Start and end dates|1943|7|5|1943|8|23}}
            }}
            """;

        // Act
        string? extracted = WikitextCleaner.ExtractTemplateBlock(
            wikiText,
            "{{Infobox military conflict",
            requiredKeyword: "World War II");

        // Assert
        Assert.NotNull(extracted);
        Assert.Contains("Battle of Kursk", extracted);
        Assert.DoesNotContain("Battle of Waterloo", extracted);

        RenderDecoratedReport(
            nameof(ExtractTemplateBlock_WithNestedBracesAndRequiredKeyword_ExtractsMatchingBlock),
            passed: true,
            details: "* Extracted matching nested WW2 template block while skipping earlier non-WW2 block.",
            ConsoleColor.Green
        );
    }

    /// <summary>
    /// Verifies that <see cref="WikitextCleaner.CleanMarkup"/> preserves numeric thousand separators
    /// (such as <c>180,000</c>), decodes unit conversion templates, strips references and HTML comments,
    /// and expands casualty abbreviations.
    /// </summary>
    [Fact]
    public void CleanMarkup_PreservesNumbersAndExpandsCasualtyAbbreviations()
    {
        // Arrange
        string raw = "<!-- comment --> 180,000 troops, {{convert|21300|lt|MT}}<ref>Source citation</ref>, 4,414 {{KIA}}, 6,000 {{WIA}}, 1,200 MIA, 500 POW";

        // Act
        string cleaned = WikitextCleaner.CleanMarkup(raw);

        // Assert
        Assert.Contains("180,000 troops", cleaned);
        Assert.Contains("21300 lt", cleaned);
        Assert.Contains("4,414 killed in action", cleaned);
        Assert.Contains("6,000 wounded in action", cleaned);
        Assert.Contains("1,200 missing in action", cleaned);
        Assert.Contains("500 prisoners of war", cleaned);
        Assert.DoesNotContain("Source citation", cleaned);
        Assert.DoesNotContain("comment", cleaned);

        RenderDecoratedReport(
            nameof(CleanMarkup_PreservesNumbersAndExpandsCasualtyAbbreviations),
            passed: true,
            details: $"* Cleaned output: {cleaned}",
            ConsoleColor.Cyan
        );
    }

    /// <summary>
    /// Verifies that numeric and text-based Wikipedia date templates are formatted cleanly into readable dates.
    /// </summary>
    /// <param name="rawTemplate">The raw Wikitext date template input.</param>
    /// <param name="expectedDate">The expected human-readable date string.</param>
    [Theory]
    [InlineData("{{Start date|1944|6|6}}", "6 June 1944")]
    [InlineData("{{Start and end dates|1942|6|28|1942|11|24}}", "1942-6-28 to 1942-11-24")]
    [InlineData("{{Date and age|7 December 1941}}", "7 December 1941")]
    public void CleanMarkup_DateTemplates_FormatsReadableDates(string rawTemplate, string expectedDate)
    {
        // Act
        string cleaned = WikitextCleaner.CleanMarkup(rawTemplate);

        // Assert
        Assert.Equal(expectedDate, cleaned);

        RenderDecoratedReport(
            nameof(CleanMarkup_DateTemplates_FormatsReadableDates),
            passed: true,
            details: $"* Template '{rawTemplate}' cleaned to '{cleaned}'.",
            ConsoleColor.Yellow
        );
    }

    /// <summary>
    /// Verifies that <see cref="WikitextCleaner.GetField"/> returns <see cref="WikitextCleaner.MissingFieldFallback"/>
    /// when a requested infobox parameter is absent or empty.
    /// </summary>
    [Fact]
    public void GetField_WhenMissingOrBlank_ReturnsMissingFieldFallback()
    {
        // Arrange
        string infobox = """
            {{Infobox military conflict
            | conflict = Sample Battle
            | territory =
            }}
            """;

        // Act
        string missingValue = WikitextCleaner.GetField(infobox, "casualties1");
        string blankValue = WikitextCleaner.GetField(infobox, "territory");

        // Assert
        Assert.Equal(WikitextCleaner.MissingFieldFallback, missingValue);
        Assert.Equal(WikitextCleaner.MissingFieldFallback, blankValue);

        RenderDecoratedReport(
            nameof(GetField_WhenMissingOrBlank_ReturnsMissingFieldFallback),
            passed: true,
            details: "* Missing and blank fields both returned MissingFieldFallback.",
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
