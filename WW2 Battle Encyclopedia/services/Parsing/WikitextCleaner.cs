using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace ww2_book_project.services.parsing;

/// <summary>
/// Provides helper methods for extracting infobox blocks and cleaning Wikitext markup into readable plain text.
/// </summary>
public static class WikitextCleaner
{
    /// <summary>
    /// The default fallback text returned when a requested infobox field is absent or empty.
    /// </summary>
    public const string MissingFieldFallback = "Not specified in source";

    /// <summary>
    /// Extracts the first balanced template block matching <paramref name="templatePrefix"/>
    /// that optionally contains <paramref name="requiredKeyword"/>.
    /// </summary>
    /// <param name="wikiText">The full raw Wikitext document to search.</param>
    /// <param name="templatePrefix">The opening template prefix (for example, <c>"{{Infobox military conflict"</c>).</param>
    /// <param name="requiredKeyword">An optional case-insensitive substring that must appear inside the block.</param>
    /// <returns>The matched template block including outer braces, or <see langword="null"/> if not found.</returns>
    public static string? ExtractTemplateBlock(string wikiText, string templatePrefix, string? requiredKeyword = null)
    {
        int searchIndex = 0;

        while ((searchIndex = wikiText.IndexOf(templatePrefix, searchIndex, StringComparison.OrdinalIgnoreCase)) != -1)
        {
            int depth = 0;
            int endIndex = -1;

            for (int i = searchIndex; i < wikiText.Length - 1; i++)
            {
                if (wikiText[i] == '{' && wikiText[i + 1] == '{')
                {
                    depth++;
                    i++;
                }
                else if (wikiText[i] == '}' && wikiText[i + 1] == '}')
                {
                    depth--;
                    i++;
                    if (depth == 0)
                    {
                        endIndex = i;
                        break;
                    }
                }
            }

            if (endIndex == -1)
                break;

            string block = wikiText.Substring(searchIndex, endIndex - searchIndex + 1);
            if (requiredKeyword is null || block.Contains(requiredKeyword, StringComparison.OrdinalIgnoreCase))
                return block;

            searchIndex = endIndex + 1;
        }

        return null;
    }

    /// <summary>
    /// Extracts and cleans the first non-empty parameter matching any of <paramref name="fieldNames"/>.
    /// </summary>
    /// <param name="infobox">The extracted Wikitext infobox block.</param>
    /// <param name="fieldNames">Ordered candidate parameter names to inspect.</param>
    /// <returns>The cleaned field value, or <see cref="MissingFieldFallback"/> if none are populated.</returns>
    public static string GetFirstAvailableField(string infobox, params string[] fieldNames)
    {
        foreach (string name in fieldNames)
        {
            string value = GetField(infobox, name);
            if (value != MissingFieldFallback)
                return value;
        }
        return MissingFieldFallback;
    }

    /// <summary>
    /// Extracts and cleans a single named parameter from an infobox block.
    /// </summary>
    /// <param name="infobox">The extracted Wikitext infobox block.</param>
    /// <param name="fieldName">The case-insensitive parameter name to extract.</param>
    /// <returns>The cleaned plain-text value, or <see cref="MissingFieldFallback"/> if absent or blank.</returns>
    public static string GetField(string infobox, string fieldName)
    {
        var startMatch = Regex.Match(
            infobox,
            $@"^\s*\|\s*{fieldName}\s*=\s*",
            RegexOptions.Multiline | RegexOptions.IgnoreCase);

        if (!startMatch.Success)
            return MissingFieldFallback;

        int valueStart = startMatch.Index + startMatch.Length;
        int braceDepth = 0;
        int bracketDepth = 0;
        int valueEnd = infobox.Length;

        for (int i = valueStart; i < infobox.Length; i++)
        {
            if (i + 1 < infobox.Length)
            {
                if (infobox[i] == '{' && infobox[i + 1] == '{') { braceDepth++; i++; continue; }
                if (infobox[i] == '}' && infobox[i + 1] == '}')
                {
                    if (braceDepth == 0) { valueEnd = i; break; }
                    braceDepth--;
                    i++;
                    continue;
                }
                if (infobox[i] == '[' && infobox[i + 1] == '[') { bracketDepth++; i++; continue; }
                if (infobox[i] == ']' && infobox[i + 1] == ']') { bracketDepth = Math.Max(0, bracketDepth - 1); i++; continue; }
            }

            if (braceDepth == 0 && bracketDepth == 0 && infobox[i] == '\n')
            {
                int nextIdx = i + 1;
                while (nextIdx < infobox.Length && (infobox[nextIdx] == ' ' || infobox[nextIdx] == '\t' || infobox[nextIdx] == '\r'))
                    nextIdx++;

                if (nextIdx < infobox.Length && infobox[nextIdx] == '|')
                {
                    valueEnd = i;
                    break;
                }
            }
        }

        string text = infobox.Substring(valueStart, valueEnd - valueStart);
        if (string.IsNullOrWhiteSpace(text))
            return MissingFieldFallback;

        return CleanMarkup(text);
    }

    /// <summary>
    /// Strips Wikitext templates, links, comments, and HTML tags while preserving dates, flags, and list items.
    /// </summary>
    /// <param name="rawText">The raw Wikitext parameter value to sanitize.</param>
    /// <returns>Readable plain text, or <see cref="MissingFieldFallback"/> if empty after cleaning.</returns>
    public static string CleanMarkup(string rawText)
    {
        string text = rawText;

        // 1. Remove HTML comments <!-- ... --> and <ref>...</ref> tags
        text = Regex.Replace(text, @"<!--.*?-->", "", RegexOptions.Singleline);
        text = Regex.Replace(text, @"<ref[^>]*>.*?</ref>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"<ref[^/>]*/>", "", RegexOptions.IgnoreCase);

        // 2. Preserve numeric date templates: {{Start and end dates|...}}, {{Start date and age|YYYY|MM|DD}}, {{Start date|...}}
        text = Regex.Replace(
            text,
            @"\{\{Start and end dates\s*\|(?:[^|}]*=[^|}]*\|)*\s*(\d{4})\s*\|\s*(\d{1,2})\s*\|\s*(\d{1,2})\s*\|\s*(\d{4})\s*\|\s*(\d{1,2})\s*\|\s*(\d{1,2})[^}]*\}\}",
            "$1-$2-$3 to $4-$5-$6",
            RegexOptions.IgnoreCase);
        text = Regex.Replace(
            text,
            @"\{\{(?:Start|End) date(?: and age)?\s*\|(?:[^|}]*=[^|}]*\|)*\s*(\d{4})\s*\|\s*(\d{1,2})\s*\|\s*(\d{1,2})[^}]*\}\}",
            m => FormatIsoDate(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value),
            RegexOptions.IgnoreCase);

        // 3. Preserve text-based date templates like {{Date and age|6 June 1944}} or {{Date|6 June 1944}}
        text = Regex.Replace(
            text,
            @"\{\{Date(?: and age)?\s*\|\s*([^|}]+)[^}]*\}\}",
            "$1",
            RegexOptions.IgnoreCase);

        // 4. Extract country/entity names from {{Flag|United States|1912}}, {{Flagcountry|Empire of Japan}}, etc.
        text = Regex.Replace(
            text,
            @"\{\{(?:flag|flagu|flagcountry|navy|army|air force)\s*\|\s*([^|}]+)[^}]*\}\}",
            "$1",
            RegexOptions.IgnoreCase);

        // 5. Convert {{convert|21300|lt|MT|...}} -> 21300 lt
        text = Regex.Replace(
            text,
            @"\{\{convert\s*\|\s*([^|}]+)\s*\|\s*([^|}]+)[^}]*\}\}",
            "$1 $2",
            RegexOptions.IgnoreCase);

        // 6. Unwrap list and inline wrapper templates including {{ublist|...}}, {{Plainlist|...}}, and {{nowrap|...}}
        text = Regex.Replace(
            text,
            @"\{\{(?:unbulleted list|bulleted list|ublist|ubl|plain\s*list|hlist|flatlist|nowrap|nobold|small)\s*\|",
            "",
            RegexOptions.IgnoreCase);

        // 7. Convert military casualty templates {{KIA}}, {{WIA}}, {{MIA}}, {{POW}} BEFORE stripping generic templates
        text = Regex.Replace(text, @"\{\{\s*KIA\s*\}\}", "killed in action", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"\{\{\s*WIA\s*\}\}", "wounded in action", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"\{\{\s*MIA\s*\}\}", "missing in action", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"\{\{\s*POW\s*\}\}", "prisoners of war", RegexOptions.IgnoreCase);

        // 8. Repeatedly strip remaining decorative/icon templates like {{Flagdeco|...}}, {{flagicon|...}}
        string previous;
        do
        {
            previous = text;
            text = Regex.Replace(text, @"\{\{[^{}]*\}\}", "");
        } while (text != previous);

        // 9. Clean up stray closing braces, wiki links, quotes, HTML tags, and bullet asterisks
        text = text.Replace("}}", "");
        text = Regex.Replace(text, @"\[\[(?:[^|\]]*\|)?([^\]]+)\]\]", "$1");
        text = text.Replace("'''", "").Replace("''", "");
        text = Regex.Replace(text, @"<[^>]+>", ", ");
        text = Regex.Replace(text, @"(?:^|\r?\n)\s*\*+\s*", ", ");
        text = text.Replace("|", ", ").Replace("\r", " ").Replace("\n", ", ");

        // 10. Expand standalone military casualty abbreviations (when not wrapped in braces)
        text = Regex.Replace(text, @"\bKIA\b", "killed in action");
        text = Regex.Replace(text, @"\bWIA\b", "wounded in action");
        text = Regex.Replace(text, @"\bMIA\b", "missing in action");
        text = Regex.Replace(text, @"\bPOW\b", "prisoners of war");

        // 11. Decode HTML entities (&nbsp;, &ndash;, etc.) and remove empty parentheses
        text = WebUtility.HtmlDecode(text);
        text = Regex.Replace(text, @"\(\s*\)", "");

        // 12. Normalize commas ONLY when NOT followed by a digit (so 180,000 stays 180,000!)
        string cleaned = Regex.Replace(text, @"(?:\s*,(?!\d)\s*)+", ", ")
                              .Replace("  ", " ")
                              .Trim(' ', ',', '*', '-');

        return string.IsNullOrWhiteSpace(cleaned) ? MissingFieldFallback : cleaned;
    }

    private static string FormatIsoDate(string year, string month, string day)
    {
        if (int.TryParse(year, out int y) && int.TryParse(month, out int m) && int.TryParse(day, out int d))
        {
            try
            {
                return new DateTime(y, m, d).ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
            }
            catch
            {
                // Fallback if Wikipedia date parts are partial
            }
        }
        return $"{day}/{month}/{year}";
    }
}