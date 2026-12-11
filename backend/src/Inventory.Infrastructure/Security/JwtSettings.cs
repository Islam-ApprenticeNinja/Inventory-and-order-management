namespace Inventory.Infrastructure.Security;

public class JwtSettings
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "InventoryManagementAPI";
    public string Audience { get; set; } = "InventoryManagementClient";
    public string SecretKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 480;

    public static string ResolveSigningKey(string? configuredKey, bool isDevelopment)
    {
        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            if (configuredKey.Length < 32)
            {
                throw new InvalidOperationException("Jwt:SecretKey must be at least 32 characters long.");
            }
            return configuredKey;
        }

        if (!isDevelopment)
        {
            throw new InvalidOperationException(
                "Jwt:SecretKey must be configured via environment variables or user secrets in non-development environments.");
        }

        // Store ephemeral local dev key outside the repository so no secret is ever committed.
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            localAppData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".local",
                "share");
        }

        var keyDir = Path.Combine(localAppData, Persistence.DatabasePathResolver.DefaultFolderName);
        Directory.CreateDirectory(keyDir);
        var keyPath = Path.Combine(keyDir, "jwt-dev.key");

        if (File.Exists(keyPath))
        {
            var existing = File.ReadAllText(keyPath).Trim();
            if (existing.Length >= 32)
            {
                return existing;
            }
        }

        var generated = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
        File.WriteAllText(keyPath, generated);
        return generated;
    }
}
