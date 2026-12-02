namespace ww2_book_project.data;
using ww2_book_project.models;

/// <summary>
/// Defines a persistence contract for caching and retrieving World War II battle records locally.
/// </summary>
public interface IBattleRepository
{
    /// <summary>
    /// Ensures that the backing database and required schema tables exist before queries are executed.
    /// </summary>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during database initialization.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous initialization operation.</returns>
    Task InitializeAsync(CancellationToken ct = default);

    /// <summary>
    /// Searches the local cache for a battle matching the given normalized query or canonical title.
    /// </summary>
    /// <param name="normalizedName">The trimmed, lowercase battle name or query key to look up.</param>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during the database query.</param>
    /// <returns>
    /// A populated <see cref="BattleInfo"/> with <see cref="BattleInfo.IsFromCache"/> set to <see langword="true"/>
    /// if a matching record is found; otherwise, <see langword="null"/>.
    /// </returns>
    Task<BattleInfo?> GetBattleByNameAsync(string normalizedName, CancellationToken ct = default);

    /// <summary>
    /// Persists a newly fetched battle and its associated commanders into the local cache if not already stored.
    /// </summary>
    /// <param name="battle">The <see cref="BattleInfo"/> domain record to persist.</param>
    /// <param name="originalQuery">The original search query that resolved to this battle.</param>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during the save operation.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous save operation.</returns>
    Task SaveBattleAsync(BattleInfo battle, string originalQuery, CancellationToken ct = default);

    /// <summary>
    /// Retrieves the titles of all World War II battles currently stored in the local cache.
    /// </summary>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during the database query.</param>
    /// <returns>A list of cached battle titles.</returns>
    Task<List<string>> GetCachedBattleTitlesAsync(CancellationToken ct = default);
}