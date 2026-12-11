using Inventory.Application.Interfaces;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Persistence.Queries;
using Inventory.Infrastructure.Persistence.Repositories;
using Inventory.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment)
    {
        var connectionString = DatabasePathResolver.ResolveConnectionString(configuration);

        services.AddDbContext<InventoryDbContext>(options =>
            options.UseSqlite(connectionString, sqlite =>
                sqlite.MigrationsAssembly(typeof(InventoryDbContext).Assembly.FullName)));

        var jwtSection = configuration.GetSection(JwtSettings.SectionName);
        var resolvedKey = JwtSettings.ResolveSigningKey(jwtSection["SecretKey"], isDevelopment);

        services.Configure<JwtSettings>(options =>
        {
            options.Issuer = jwtSection["Issuer"] ?? "InventoryManagementAPI";
            options.Audience = jwtSection["Audience"] ?? "InventoryManagementClient";
            options.SecretKey = resolvedKey;
            if (int.TryParse(jwtSection["ExpirationMinutes"], out var exp) && exp > 0)
            {
                options.ExpirationMinutes = exp;
            }
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IPasswordHashService, PasswordHashService>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IDashboardQueryService, DashboardQueryService>();

        services.AddScoped<DataSeeder>();
        services.AddScoped<DatabaseInitializer>();

        return services;
    }
}
