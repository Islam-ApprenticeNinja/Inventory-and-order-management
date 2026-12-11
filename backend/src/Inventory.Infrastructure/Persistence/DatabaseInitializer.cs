using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Inventory.Infrastructure.Persistence;

public class DatabaseInitializer
{
    private readonly InventoryDbContext _dbContext;
    private readonly DataSeeder _seeder;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        InventoryDbContext dbContext,
        DataSeeder seeder,
        ILogger<DatabaseInitializer> logger)
    {
        _dbContext = dbContext;
        _seeder = seeder;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Applying pending EF Core migrations...");
            await _dbContext.Database.MigrateAsync(cancellationToken);

            // Enable SQLite foreign keys and WAL mode for safer concurrent reads/writes
            await _dbContext.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON;", cancellationToken);
            if (_dbContext.Database.IsSqlite())
            {
                var dataSource = _dbContext.Database.GetDbConnection().DataSource;
                if (!string.Equals(dataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
                {
                    await _dbContext.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = WAL;", cancellationToken);
                }
            }

            await _seeder.SeedAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while initializing the SQLite database.");
            throw;
        }
    }
}
