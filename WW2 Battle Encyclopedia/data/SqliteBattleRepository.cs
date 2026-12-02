using Microsoft.EntityFrameworkCore;
using ww2_book_project.models;

namespace ww2_book_project.data;

/// <summary>
/// Implements <see cref="IBattleRepository"/> using Entity Framework Core and a local SQLite database
/// to cache and retrieve World War II battles and their commanders.
/// </summary>
public class SqliteBattleRepository : IBattleRepository, IAsyncDisposable
{
    private readonly BattleDbContext _db = new();

    /// <summary>
    /// Ensures that the underlying SQLite database file and schema tables are created.
    /// </summary>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during database initialization.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous initialization operation.</returns>
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await _db.Database.EnsureCreatedAsync(ct);
    }

    /// <summary>
    /// Queries the SQLite database for a cached battle matching either the normalized search query
    /// or the canonical article title, including its related commanders.
    /// </summary>
    /// <param name="normalizedName">The normalized battle name or search query to look up.</param>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during the database query.</param>
    /// <returns>
    /// A <see cref="BattleInfo"/> instance populated from the database when found;
    /// otherwise, <see langword="null"/>.
    /// </returns>
    public async Task<BattleInfo?> GetBattleByNameAsync(string normalizedName, CancellationToken ct = default)
    {
        string key = normalizedName.Trim().ToLowerInvariant();

        BattleEntity? found = await _db.Battles
            .Include(b => b.Commanders)
            .FirstOrDefaultAsync(
                b => b.NormalizedQuery == key || b.Title.ToLower() == key,
                ct);

        if (found is null)
            return null;

        // Map persisted CommanderEntity rows back to immutable CommanderProfile domain records
        var commanders = found.Commanders
            .Select(c => new CommanderProfile(c.Name, c.Side, c.RoleAndDescription))
            .ToList();

        return new BattleInfo(
            Title: found.Title,
            Date: found.Date,
            Front: found.Front,
            Belligerents: found.Belligerents,
            Strength: found.Strength,
            Casualties: found.Casualties,
            Result: found.Result,
            Commanders: commanders,
            NextMajorBattleTitle: found.NextMajorBattleTitle,
            IsFromCache: true
        );
    }

    /// <summary>
    /// Saves a battle and its commanders to the SQLite database if no matching record already exists
    /// by normalized query or canonical title.
    /// </summary>
    /// <param name="battle">The <see cref="BattleInfo"/> record to persist.</param>
    /// <param name="originalQuery">The original user search query associated with this battle.</param>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during the database write.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous save operation.</returns>
    public async Task SaveBattleAsync(BattleInfo battle, string originalQuery, CancellationToken ct = default)
    {
        string normalizedQuery = originalQuery.Trim().ToLowerInvariant();
        string normalizedTitle = battle.Title.Trim().ToLowerInvariant();

        bool alreadyExists = await _db.Battles.AnyAsync(
            b => b.NormalizedQuery == normalizedQuery || b.Title.ToLower() == normalizedTitle,
            ct);

        if (alreadyExists)
            return;

        var entity = new BattleEntity
        {
            Title = battle.Title,
            NormalizedQuery = normalizedQuery,
            Date = battle.Date,
            Front = battle.Front,
            Belligerents = battle.Belligerents,
            Strength = battle.Strength,
            Casualties = battle.Casualties,
            Result = battle.Result,
            NextMajorBattleTitle = battle.NextMajorBattleTitle,
            CachedAtUtc = DateTime.UtcNow,
            Commanders = battle.Commanders
                .Select(c => new CommanderEntity
                {
                    Name = c.Name,
                    Side = c.Side,
                    RoleAndDescription = c.RoleAndDescription
                })
                .ToList()
        };

        _db.Battles.Add(entity);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Retrieves the titles of all battles currently cached in the local SQLite database.
    /// </summary>
    /// <param name="ct">A <see cref="CancellationToken"/> to observe during the database query.</param>
    /// <returns>A <see cref="List{T}"/> containing the title of each cached battle.</returns>
    public async Task<List<string>> GetCachedBattleTitlesAsync(CancellationToken ct = default)
    {
        return await _db.Battles
            .Select(b => b.Title)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Asynchronously releases the underlying <see cref="BattleDbContext"/> and closes the database connection.
    /// </summary>
    /// <returns>A <see cref="ValueTask"/> representing the asynchronous dispose operation.</returns>
    public ValueTask DisposeAsync()
    {
        return _db.DisposeAsync();
    }
}