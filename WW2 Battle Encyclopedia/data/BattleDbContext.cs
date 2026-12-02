using Microsoft.EntityFrameworkCore;

namespace ww2_book_project.data;

/// <summary>
/// Represents the Entity Framework Core database context for persisting and querying
/// cached World War II battles and their associated commanders in a local SQLite database.
/// </summary>
public class BattleDbContext : DbContext
{
    /// <summary>
    /// Gets the <see cref="DbSet{TEntity}"/> for stored <see cref="BattleEntity"/> records.
    /// </summary>
    public DbSet<BattleEntity> Battles => Set<BattleEntity>();

    /// <summary>
    /// Gets the <see cref="DbSet{TEntity}"/> for stored <see cref="CommanderEntity"/> records.
    /// </summary>
    public DbSet<CommanderEntity> Commanders => Set<CommanderEntity>();

    /// <summary>
    /// Configures the database provider to use the local <c>ww2_battles.db</c> SQLite database file.
    /// </summary>
    /// <param name="options">The builder used to create or modify options for this context.</param>
    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite("Data Source=ww2_battles.db");
}