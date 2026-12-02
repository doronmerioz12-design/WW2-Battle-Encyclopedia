namespace ww2_book_project.services.parsing;

/// <summary>
/// Parses standard World War II battle articles formatted with Wikipedia's
/// <c>{{Infobox military conflict}}</c> template.
/// </summary>
public class MilitaryInfoboxParserStrategy : IBattleParserStrategy
{
    /// <summary>
    /// Determines whether the Wikitext contains an <c>{{Infobox military conflict}}</c> template
    /// and references World War II either inside the infobox or elsewhere in the article body.
    /// </summary>
    /// <param name="wikiText">The raw Wikitext source of the Wikipedia article.</param>
    /// <returns>
    /// <see langword="true"/> if a military conflict infobox belonging to World War II is present;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public bool CanParse(string wikiText)
    {
        string? infobox = WikitextCleaner.ExtractTemplateBlock(wikiText, "{{Infobox military conflict");
        if (infobox is null)
            return false;

        return infobox.Contains("World War II", StringComparison.OrdinalIgnoreCase)
            || infobox.Contains("Second World War", StringComparison.OrdinalIgnoreCase)
            || wikiText.Contains("World War II", StringComparison.OrdinalIgnoreCase)
            || wikiText.Contains("Second World War", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Extracts date, location, belligerents, force strength, casualties, outcome, sequel battle,
    /// and top commanders from a <c>{{Infobox military conflict}}</c> template block.
    /// </summary>
    /// <param name="wikiText">The raw Wikitext source of the Wikipedia article.</param>
    /// <returns>
    /// A populated <see cref="ParsedBattleData"/> instance if the infobox is found;
    /// otherwise, <see langword="null"/>.
    /// </returns>
    public ParsedBattleData? Parse(string wikiText)
    {
        string? infobox = WikitextCleaner.ExtractTemplateBlock(wikiText, "{{Infobox military conflict");
        if (infobox is null)
            return null;

        string date = WikitextCleaner.GetFirstAvailableField(infobox, "date");
        string front = WikitextCleaner.GetFirstAvailableField(infobox, "place", "location", "partof", "part_of");

        string side1 = JoinAvailableFields(infobox, "combatant1", "combatant1a", "combatant1b", "combatant1c", "belligerents1");
        string side2 = JoinAvailableFields(infobox, "combatant2", "combatant2a", "combatant2b", "combatant2c", "belligerents2");

        string s1Strength = JoinAvailableFields(infobox, "strength1", "strength1a", "strength1b");
        string s2Strength = JoinAvailableFields(infobox, "strength2", "strength2a", "strength2b");
        string strength = $"\n  [{side1}]: {s1Strength}\n  [{side2}]: {s2Strength}";

        string s1Casualties = JoinAvailableFields(infobox, "casualties1", "casualties1a", "casualties1b");
        string s2Casualties = JoinAvailableFields(infobox, "casualties2", "casualties2a", "casualties2b");
        string casualties = $"\n  [{side1}]: {s1Casualties}\n  [{side2}]: {s2Casualties}";

        string result = WikitextCleaner.GetFirstAvailableField(infobox, "result");

        string rawNext = WikitextCleaner.GetFirstAvailableField(infobox, "next", "after");
        string? nextBattle = rawNext == WikitextCleaner.MissingFieldFallback ? null : rawNext;

        List<string> side1Commanders = ExtractCommanders(infobox, "commander1", "commander1a", "commander1b");
        List<string> side2Commanders = ExtractCommanders(infobox, "commander2", "commander2a", "commander2b");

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
    /// Combines multiple distinct infobox sub-fields (for example, <c>combatant1a</c> and <c>combatant1b</c>)
    /// into a single comma-separated string for multi-phase battle infoboxes.
    /// </summary>
    /// <param name="infobox">The extracted Wikitext infobox block.</param>
    /// <param name="fieldNames">The candidate infobox parameter names to read and merge.</param>
    /// <returns>
    /// A comma-separated string of all non-empty distinct field values, or
    /// <see cref="WikitextCleaner.MissingFieldFallback"/> when none of the fields are populated.
    /// </returns>
    private static string JoinAvailableFields(string infobox, params string[] fieldNames)
    {
        var values = fieldNames
            .Select(name => WikitextCleaner.GetField(infobox, name))
            .Where(val => val != WikitextCleaner.MissingFieldFallback)
            .Distinct()
            .ToList();

        return values.Count > 0
            ? string.Join(", ", values)
            : WikitextCleaner.MissingFieldFallback;
    }

    /// <summary>
    /// Extracts up to three cleaned commander names from the specified infobox commander fields.
    /// </summary>
    /// <param name="infobox">The extracted Wikitext infobox block.</param>
    /// <param name="fieldNames">The commander parameter names to inspect (for example, <c>commander1</c>).</param>
    /// <returns>A list of up to three sanitized commander names, or an empty list if none are present.</returns>
    private static List<string> ExtractCommanders(string infobox, params string[] fieldNames)
    {
        string raw = JoinAvailableFields(infobox, fieldNames);
        if (raw == WikitextCleaner.MissingFieldFallback)
            return new List<string>();

        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                  .Select(n => n.Trim(' ', '*', '-'))
                  .Where(n => n.Length > 2)
                  .Take(3)
                  .ToList();
    }
}