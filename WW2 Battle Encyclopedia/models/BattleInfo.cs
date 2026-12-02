namespace ww2_book_project.models;

/// <summary>
/// Represents an immutable domain model containing structured historical information
/// about a World War II battle or military operation.
/// </summary>
/// <param name="Title">The canonical Wikipedia article title of the battle.</param>
/// <param name="Date">The date or date span during which the battle occurred.</param>
/// <param name="Front">The geographic location, theater, or military front of the engagement.</param>
/// <param name="Belligerents">The opposing belligerent countries, coalitions, or military forces.</param>
/// <param name="Strength">The reported force strength figures for each opposing side.</param>
/// <param name="Casualties">The reported casualty and equipment loss figures for each side.</param>
/// <param name="Result">The historical outcome or decisive result of the conflict.</param>
/// <param name="Commanders">The list of key military commanders and leaders involved, with biographical summaries.</param>
/// <param name="NextMajorBattleTitle">The title of the subsequent major battle in the campaign, if available.</param>
/// <param name="IsFromCache">
/// <see langword="true"/> if this record was retrieved from the local SQLite cache;
/// <see langword="false"/> if it was freshly fetched from the Wikipedia API.
/// </param>
public record BattleInfo(
    string Title,
    string Date,
    string Front,
    string Belligerents,
    string Strength,
    string Casualties,
    string Result,
    List<CommanderProfile> Commanders,
    string? NextMajorBattleTitle,
    bool IsFromCache);