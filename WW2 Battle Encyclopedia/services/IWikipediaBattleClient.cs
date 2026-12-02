using ww2_book_project.models;

namespace ww2_book_project.services;

/// <summary>
/// Defines a contract for retrieving and parsing World War II battle details from Wikipedia.
/// </summary>
public interface IWikipediaBattleClient
{
    /// <summary>
    /// Searches Wikipedia for a World War II battle matching the specified query and parses its details.
    /// </summary>
    /// <param name="searchQuery">The user-provided battle name or search phrase.</param>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe while waiting for the network operations to complete.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains a populated
    /// <see cref="BattleInfo"/> record if a matching battle is found; otherwise, <see langword="null"/>.
    /// </returns>
    Task<BattleInfo?> FetchBattleAsync(string searchQuery, CancellationToken ct = default);
}