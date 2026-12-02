using ww2_book_project.models;

namespace ww2_book_project;

/// <summary>
/// Provides extension methods for normalizing user search queries and formatting battle details.
/// </summary>
public static class BattleExtensions
{
    /// <summary>
    /// Trims leading and trailing whitespace and converts the input query to lowercase invariant
    /// for consistent cache lookups.
    /// </summary>
    /// <param name="rawInput">The raw search query entered by the user.</param>
    /// <returns>
    /// A normalized lowercase string, or <see cref="string.Empty"/> if <paramref name="rawInput"/> is null or whitespace.
    /// </returns>
    public static string NormalizeQuery(this string rawInput)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
            return string.Empty;

        return rawInput.Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Formats a human-readable English answer for the specified battle attribute or menu option.
    /// </summary>
    /// <param name="battle">The <see cref="BattleInfo"/> instance containing the battle details.</param>
    /// <param name="option">The selected <see cref="BattleQuestionOption"/>.</param>
    /// <returns>A formatted English string representing the requested battle information.</returns>
    public static string FormatAnswer(this BattleInfo battle, BattleQuestionOption option) => option switch
    {
        BattleQuestionOption.Belligerents    => $"Belligerents: {battle.Belligerents}",
        BattleQuestionOption.Date            => $"Date: {battle.Date}",
        BattleQuestionOption.Strength        => $"Strength: {battle.Strength}",
        BattleQuestionOption.Front           => $"Front / Location: {battle.Front}",
        BattleQuestionOption.Casualties      => $"Casualties: {battle.Casualties}",
        BattleQuestionOption.Result          => $"Result: {battle.Result}",
        BattleQuestionOption.Commanders      => battle.Commanders.Count == 0
            ? "Commanders & Leaders: No commanders listed in the source."
            : "Commanders & Leaders:\n" + 
              string.Join("\n", battle.Commanders.
                  Select(c => $"- {c.Name} ({c.Side}): {c.RoleAndDescription}")),
        BattleQuestionOption.NextMajorBattle => battle.NextMajorBattleTitle is { } next
            ? $"Next Major Battle: {next}"
            : "Next Major Battle: No direct sequel battle specified.",
        BattleQuestionOption.BackToSearch    => "Returning to battle search...",
        _                                    => "Invalid option selected."
    };
}