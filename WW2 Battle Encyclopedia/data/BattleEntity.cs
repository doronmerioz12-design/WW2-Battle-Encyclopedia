namespace ww2_book_project.data;

/// <summary>
/// Represents a cached World War II battle row stored in the local SQLite database.
/// </summary>
public class BattleEntity
{
    /// <summary>
    /// Gets or sets the auto-generated primary key of the battle record.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the canonical Wikipedia article title of the battle.
    /// </summary>
    public string Title { get; set; } = "";

    /// <summary>
    /// Gets or sets the date or date range during which the battle took place.
    /// </summary>
    public string Date { get; set; } = "";

    /// <summary>
    /// Gets or sets the normalized (trimmed, lowercase) search query originally used to cache this battle.
    /// </summary>
    public string NormalizedQuery { get; set; } = "";

    /// <summary>
    /// Gets or sets an optional string representation of when the record was created.
    /// </summary>
    public string DateCreated { get; set; } = "";

    /// <summary>
    /// Gets or sets the theater, front, or geographic location of the battle.
    /// </summary>
    public string Front { get; set; } = "";

    /// <summary>
    /// Gets or sets the formatted string listing the opposing belligerent forces.
    /// </summary>
    public string Belligerents { get; set; } = "";

    /// <summary>
    /// Gets or sets the formatted military strength figures for each opposing side.
    /// </summary>
    public string Strength { get; set; } = "";

    /// <summary>
    /// Gets or sets the formatted casualty and loss figures for each opposing side.
    /// </summary>
    public string Casualties { get; set; } = "";

    /// <summary>
    /// Gets or sets the historical outcome or decisive result of the battle.
    /// </summary>
    public string Result { get; set; } = "";

    /// <summary>
    /// Gets or sets the title of the subsequent major battle in the campaign, if specified.
    /// </summary>
    public string? NextMajorBattleTitle { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp indicating when this battle was saved to the local cache.
    /// </summary>
    public DateTime CachedAtUtc { get; set; }

    /// <summary>
    /// Gets or sets the collection of key commanders associated with this battle.
    /// </summary>
    public List<CommanderEntity> Commanders { get; set; } = new();
}