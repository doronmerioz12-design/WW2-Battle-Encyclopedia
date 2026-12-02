namespace ww2_book_project.models;

/// <summary>
/// Represents an immutable biographical profile of a military commander who participated in a battle.
/// </summary>
/// <param name="Name">The full name of the commander or leader.</param>
/// <param name="Side">The belligerent side or coalition the commander represented.</param>
/// <param name="RoleAndDescription">A short biographical summary describing the commander's role and background.</param>
public record CommanderProfile(string Name, string Side, string RoleAndDescription);
