using Microsoft.Extensions.Configuration;

namespace Inventory.Infrastructure.Persistence;

public static class DatabasePathResolver
{
    public const string DefaultFolderName = "InventoryManagement";
    public const string DefaultDatabaseFileName = "inventory.db";

    public static string ResolveConnectionString(IConfiguration configuration)
    {
        var explicitConnectionString = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(explicitConnectionString))
        {
            EnsureSqliteDirectoryExists(explicitConnectionString);
            return explicitConnectionString;
        }

        var configuredPath = configuration["Database:Path"];
        string dbPath;

        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            dbPath = Path.GetFullPath(configuredPath);
        }
        else
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localAppData))
            {
                localAppData = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".local",
                    "share");
            }

            dbPath = Path.Combine(localAppData, DefaultFolderName, DefaultDatabaseFileName);
        }

        var directory = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        return $"Data Source={dbPath}";
    }

    private static void EnsureSqliteDirectoryExists(string connectionString)
    {
        const string dataSourcePrefix = "Data Source=";
        var parts = connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var dataSourcePart = parts.FirstOrDefault(p => p.StartsWith(dataSourcePrefix, StringComparison.OrdinalIgnoreCase));
        if (dataSourcePart is null)
        {
            return;
        }

        var path = dataSourcePart[dataSourcePrefix.Length..].Trim();
        if (string.IsNullOrWhiteSpace(path) || path.Equals(":memory:", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
