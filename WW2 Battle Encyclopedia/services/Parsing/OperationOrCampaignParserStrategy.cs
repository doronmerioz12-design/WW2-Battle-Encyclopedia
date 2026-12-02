namespace ww2_book_project.services.parsing;

/// <summary>
/// Fallback parsing strategy for large World War II military operations, campaigns, or air and naval raids
/// that use <c>{{Infobox military operation}}</c> or alternative infobox parameter layouts.
/// </summary>
public class OperationOrCampaignParserStrategy : IBattleParserStrategy
{
    /// <summary>
    /// Determines whether the Wikitext contains either a World War II <c>{{Infobox military operation}}</c> block
    /// or a fallback <c>{{Infobox military conflict}}</c> block.
    /// </summary>
    /// <param name="wikiText">The raw Wikitext source of the Wikipedia article.</param>
    /// <returns>
    /// <see langword="true"/> if a supported operation or conflict template is present;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public bool CanParse(string wikiText)
    {
        return WikitextCleaner.ExtractTemplateBlock(wikiText, "{{Infobox military operation", "World War II") is not null
            || WikitextCleaner.ExtractTemplateBlock(wikiText, "{{Infobox military conflict") is not null;
    }

    /// <summary>
    /// Extracts structured World War II operation or campaign details using alternative field aliases
    /// (such as <c>executed</c>, <c>theater</c>, <c>executed_by</c>, <c>units1</c>, and <c>losses1</c>).
    /// </summary>
    /// <param name="wikiText">The raw Wikitext source of the Wikipedia article.</param>
    /// <returns>
    /// A populated <see cref="ParsedBattleData"/> record if the article describes a World War II operation;
    /// otherwise, <see langword="null"/>.
    /// </returns>
    public ParsedBattleData? Parse(string wikiText)
    {
        string? infobox =
            WikitextCleaner.ExtractTemplateBlock(wikiText, "{{Infobox military operation", "World War II")
            ?? WikitextCleaner.ExtractTemplateBlock(wikiText, "{{Infobox military conflict");

        if (infobox is null)
            return null;

        // Verify the broader article relates to World War II if not explicitly inside the infobox block
        if (!infobox.Contains("World War II", StringComparison.OrdinalIgnoreCase) &&
            !wikiText.Contains("World War II", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string date = WikitextCleaner.GetFirstAvailableField(infobox, "date", "executed", "began");
        string front = WikitextCleaner.GetFirstAvailableField
            (infobox, "location", "place", "theater", "partof", "part_of");
        string side1 = WikitextCleaner.GetFirstAvailableField
            (infobox, "belligerents1", "combatant1", "combatant1a", "executed_by");
        string side2 = WikitextCleaner.GetFirstAvailableField
            (infobox, "belligerents2", "combatant2", "combatant2a", "target");

        string s1Strength = WikitextCleaner.GetFirstAvailableField(infobox, "strength1", "units1");
        string s2Strength = WikitextCleaner.GetFirstAvailableField(infobox, "strength2", "units2");
        string strength = $"\n  [{side1}]: {s1Strength}\n  [{side2}]: {s2Strength}";

        string s1Casualties = WikitextCleaner.GetFirstAvailableField(infobox, "casualties1", "losses1");
        string s2Casualties = WikitextCleaner.GetFirstAvailableField(infobox, "casualties2", "losses2");
        string casualties = $"\n  [{side1}]: {s1Casualties}\n  [{side2}]: {s2Casualties}";

        string result = WikitextCleaner.GetFirstAvailableField(infobox, "result", "outcome");

        string rawNext = WikitextCleaner.GetFirstAvailableField(infobox, "next", "after", "campaignbox");
        string? nextBattle = rawNext == WikitextCleaner.MissingFieldFallback ? null : rawNext;

        List<string> side1Commanders = ExtractCommanders(infobox, "commander1", "commander1a", "leaders1");
        List<string> side2Commanders = ExtractCommanders(infobox, "commander2", "commander2a", "leaders2");

        return new ParsedBattleData(
            Date: date,
            Front: front,
            Side1: side1,
            Side2: side2,
            Strength: strength,
            Casualties: casualties,
            Result: result,
            NextMajorBattleTitle: nextBattle,
            Side1Commanders: side1Commanders,
            Side2Commanders: side2Commanders
        );
    }

    /// <summary>
    /// Extracts up to three cleaned commander names from the first populated field in <paramref name="fieldNames"/>.
    /// </summary>
    /// <param name="infobox">The extracted Wikitext infobox block.</param>
    /// <param name="fieldNames">Ordered candidate commander parameter names to inspect.</param>
    /// <returns>A list of up to three sanitized commander names, or an empty list if none are present.</returns>
    private static List<string> ExtractCommanders(string infobox, params string[] fieldNames)
    {
        string raw = WikitextCleaner.GetFirstAvailableField(infobox, fieldNames);
        if (raw == WikitextCleaner.MissingFieldFallback)
            return new List<string>();

        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                  .Select(n => n.Trim(' ', '*', '-'))
                  .Where(n => n.Length > 2)
                  .Take(3)
                  .ToList();
    }
}