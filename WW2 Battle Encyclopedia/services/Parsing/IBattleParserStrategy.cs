namespace ww2_book_project.services.parsing;

/// <summary>
/// Represents the structured battle fields extracted from raw Wikitext before commander biographical summaries are fetched.
/// </summary>
/// <param name="Date">The cleaned date or date range of the battle.</param>
/// <param name="Front">The cleaned theater, front, or geographic location of the battle.</param>
/// <param name="Side1">The cleaned name(s) of the first belligerent side.</param>
/// <param name="Side2">The cleaned name(s) of the second belligerent side.</param>
/// <param name="Strength">The formatted force strength comparison for both belligerent sides.</param>
/// <param name="Casualties">The formatted casualty and loss comparison for both belligerent sides.</param>
/// <param name="Result">The cleaned historical outcome of the engagement.</param>
/// <param name="NextMajorBattleTitle">The title of the next major battle in the campaign, or <see langword="null"/> if none is listed.</param>
/// <param name="Side1Commanders">Up to three key commander names extracted for the first belligerent side.</param>
/// <param name="Side2Commanders">Up to three key commander names extracted for the second belligerent side.</param>
public record ParsedBattleData(
    string Date,
    string Front,
    string Side1,
    string Side2,
    string Strength,
    string Casualties,
    string Result,
    string? NextMajorBattleTitle,
    List<string> Side1Commanders,
    List<string> Side2Commanders
);

/// <summary>
/// Defines a strategy for identifying and extracting World War II battle details from a Wikipedia article's raw Wikitext.
/// </summary>
public interface IBattleParserStrategy
{
    /// <summary>
    /// Determines whether this strategy supports and can parse the provided Wikitext document.
    /// </summary>
    /// <param name="wikiText">The full raw Wikitext source of a Wikipedia article.</param>
    /// <returns>
    /// <see langword="true"/> if this strategy recognizes a supported World War II conflict template in <paramref name="wikiText"/>;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    bool CanParse(string wikiText);

    /// <summary>
    /// Extracts structured World War II battle information from the provided Wikitext document.
    /// </summary>
    /// <param name="wikiText">The full raw Wikitext source of a Wikipedia article.</param>
    /// <returns>
    /// A populated <see cref="ParsedBattleData"/> record if extraction succeeds;
    /// otherwise, <see langword="null"/>.
    /// </returns>
    ParsedBattleData? Parse(string wikiText);
}