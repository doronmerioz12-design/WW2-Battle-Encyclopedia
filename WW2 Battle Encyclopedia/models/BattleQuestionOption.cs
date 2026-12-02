namespace ww2_book_project.models;

/// <summary>
/// Defines the interactive menu options available when inspecting a loaded World War II battle.
/// </summary>
public enum BattleQuestionOption
{
    /// <summary>
    /// Displays the opposing belligerent nations, coalitions, or military forces.
    /// </summary>
    Belligerents = 1,

    /// <summary>
    /// Displays the date or duration of the battle.
    /// </summary>
    Date = 2,

    /// <summary>
    /// Displays the estimated military strength of each opposing side.
    /// </summary>
    Strength = 3,

    /// <summary>
    /// Displays the theater, front, or geographic location of the engagement.
    /// </summary>
    Front = 4,

    /// <summary>
    /// Displays the estimated casualties and material losses for each side.
    /// </summary>
    Casualties = 5,

    /// <summary>
    /// Displays the historical result or outcome of the battle.
    /// </summary>
    Result = 6,

    /// <summary>
    /// Displays key commanders and leaders along with their biographical summaries.
    /// </summary>
    Commanders = 7,

    /// <summary>
    /// Displays and optionally navigates to the next major battle in the campaign.
    /// </summary>
    NextMajorBattle = 8,

    /// <summary>
    /// Exits the current battle menu and returns to the main battle search prompt.
    /// </summary>
    BackToSearch = 9
}
