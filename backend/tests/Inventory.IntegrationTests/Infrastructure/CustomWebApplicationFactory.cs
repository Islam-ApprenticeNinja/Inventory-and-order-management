using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Inventory.IntegrationTests.Infrastructure;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(
        Path.GetTempPath(),
        $"inventory_int_test_{Guid.NewGuid():N}.db");

    public string DbPath => _dbPath;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Path"] = _dbPath,
                ["Jwt:SecretKey"] = "IntegrationTestSuperSecretSigningKey_AtLeast32Chars!",
                ["Jwt:Issuer"] = "InventoryManagementAPI",
                ["Jwt:Audience"] = "InventoryManagementClient"
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            try
            {
                foreach (var suffix in new[] { "", "-wal", "-shm" })
                {
                    var file = _dbPath + suffix;
                    if (File.Exists(file))
                    {
                        File.Delete(file);
                    }
                }
            }
            catch
            {
                // Best-effort cleanup of isolated temp SQLite files
            }
        }
    }
}
