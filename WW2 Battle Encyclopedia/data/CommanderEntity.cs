/// <summary>
/// Represents a military commander row linked to a <see cref="ww2_book_project.data.BattleEntity"/>
/// in the local SQLite database.
/// </summary>
public class CommanderEntity
{
    /// <summary>
    /// Gets or sets the auto-generated primary key of the commander record.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the full name of the military commander or leader.
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// Gets or sets the belligerent side or coalition the commander served.
    /// </summary>
    public string Side { get; set; } = "";

    /// <summary>
    /// Gets or sets a short biographical summary describing the commander's role and background.
    /// </summary>
    public string RoleAndDescription { get; set; } = "";

    /// <summary>
    /// Gets or sets the foreign key referencing the parent <see cref="ww2_book_project.data.BattleEntity"/>.
    /// </summary>
    public int BattleEntityId { get; set; }
}