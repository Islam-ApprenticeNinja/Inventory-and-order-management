using Inventory.Application.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Inventory.Infrastructure.Persistence;

public class DataSeeder
{
    private readonly InventoryDbContext _dbContext;
    private readonly IPasswordHashService _passwordHasher;
    private readonly ILogger<DataSeeder> _logger;

    public DataSeeder(
        InventoryDbContext dbContext,
        IPasswordHashService passwordHasher,
        ILogger<DataSeeder> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        // Never overwrite or re-seed if any core domain records already exist
        if (await _dbContext.Users.AnyAsync(cancellationToken) ||
            await _dbContext.Products.AnyAsync(cancellationToken) ||
            await _dbContext.Categories.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Database already contains data. Skipping demo seeding.");
            return;
        }

        _logger.LogInformation("Database is empty. Seeding initial demo data...");

        var now = DateTime.UtcNow;

        var adminUser = new User
        {
            FullName = "Alex Morgan",
            Email = "admin@inventoryflow.local",
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAt = now.AddDays(-60)
        };
        adminUser.PasswordHash = _passwordHasher.HashPassword(adminUser, "Admin123!");

        var employeeUser = new User
        {
            FullName = "Samira Chen",
            Email = "employee@inventoryflow.local",
            Role = UserRole.Employee,
            IsActive = true,
            CreatedAt = now.AddDays(-45)
        };
        employeeUser.PasswordHash = _passwordHasher.HashPassword(employeeUser, "Employee123!");

        await _dbContext.Users.AddRangeAsync(new[] { adminUser, employeeUser }, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var categories = new[]
        {
            new Category { Name = "Electronics", Description = "Computers, monitors, audio, and smart devices", CreatedAt = now.AddDays(-50), UpdatedAt = now.AddDays(-50) },
            new Category { Name = "Office Furniture", Description = "Ergonomic chairs, standing desks, and studio fixtures", CreatedAt = now.AddDays(-50), UpdatedAt = now.AddDays(-50) },
            new Category { Name = "Accessories", Description = "Keyboards, mice, docks, cables, and peripherals", CreatedAt = now.AddDays(-50), UpdatedAt = now.AddDays(-50) },
            new Category { Name = "Networking", Description = "Routers, switches, access points, and fiber gear", CreatedAt = now.AddDays(-50), UpdatedAt = now.AddDays(-50) },
            new Category { Name = "Storage & Media", Description = "NVMe drives, NAS enclosures, and external SSDs", CreatedAt = now.AddDays(-50), UpdatedAt = now.AddDays(-50) }
        };
        await _dbContext.Categories.AddRangeAsync(categories, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var warehouses = new[]
        {
            new Warehouse
            {
                Code = "WH-MAIN",
                Name = "Central Fulfillment Hub",
                Address = "450 Commerce Parkway",
                City = "Chicago",
                Country = "United States",
                Phone = "+1 (312) 555-0140",
                IsDefault = true,
                IsActive = true,
                CreatedAt = now.AddDays(-50),
                UpdatedAt = now.AddDays(-50)
            },
            new Warehouse
            {
                Code = "WH-EAST",
                Name = "East Coast Distribution",
                Address = "88 Harbor Blvd",
                City = "Newark",
                Country = "United States",
                Phone = "+1 (973) 555-0182",
                IsDefault = false,
                IsActive = true,
                CreatedAt = now.AddDays(-45),
                UpdatedAt = now.AddDays(-45)
            },
            new Warehouse
            {
                Code = "WH-WEST",
                Name = "West Coast Depot",
                Address = "1220 Bayshore Ave",
                City = "Oakland",
                Country = "United States",
                Phone = "+1 (510) 555-0119",
                IsDefault = false,
                IsActive = true,
                CreatedAt = now.AddDays(-40),
                UpdatedAt = now.AddDays(-40)
            }
        };
        await _dbContext.Warehouses.AddRangeAsync(warehouses, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var productSpecs = new[]
        {
            new { Sku = "ELC-MON-27", Name = "UltraSharp 27\" 4K Monitor", Cat = 0, Buy = 320m, Sell = 489m, Min = 10, MainQty = 24, EastQty = 12, WestQty = 8, Desc = "IPS Black panel with USB-C 90W power delivery and factory color calibration.", Img = "https://images.unsplash.com/photo-1527443224154-c4a3942d3acf?w=300&auto=format&fit=crop" },
            new { Sku = "ELC-LAP-14", Name = "ProBook 14\" Business Laptop", Cat = 0, Buy = 820m, Sell = 1199m, Min = 8, MainQty = 14, EastQty = 6, WestQty = 5, Desc = "14-inch business ultrabook with 32GB RAM and 1TB NVMe storage.", Img = "https://images.unsplash.com/photo-1496181133206-80ce9b88a853?w=300&auto=format&fit=crop" },
            new { Sku = "ELC-AUD-01", Name = "Studio ANC Wireless Headset", Cat = 0, Buy = 110m, Sell = 189m, Min = 15, MainQty = 6, EastQty = 4, WestQty = 2, Desc = "Hybrid active noise cancellation headset tuned for clear calls.", Img = "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?w=300&auto=format&fit=crop" },
            new { Sku = "FUR-CHR-02", Name = "AeroMesh Ergonomic Task Chair", Cat = 1, Buy = 240m, Sell = 399m, Min = 6, MainQty = 11, EastQty = 5, WestQty = 4, Desc = "Breathable mesh backrest with 4D armrests and lumbar adjustment.", Img = "https://images.unsplash.com/photo-1580480055273-228ff5388ef8?w=300&auto=format&fit=crop" },
            new { Sku = "FUR-DSK-60", Name = "Dual-Motor Standing Desk 60\"", Cat = 1, Buy = 310m, Sell = 529m, Min = 5, MainQty = 3, EastQty = 1, WestQty = 0, Desc = "Quiet dual-motor sit-stand frame with walnut laminate desktop.", Img = "https://images.unsplash.com/photo-1518455027359-f3f8164ba6bd?w=300&auto=format&fit=crop" },
            new { Sku = "ACC-KBD-75", Name = "Tactile 75% Mechanical Keyboard", Cat = 2, Buy = 65m, Sell = 119m, Min = 20, MainQty = 34, EastQty = 18, WestQty = 14, Desc = "Hot-swappable aluminum mechanical keyboard with wireless tri-mode.", Img = "https://images.unsplash.com/photo-1587829741301-dc798b83add3?w=300&auto=format&fit=crop" },
            new { Sku = "ACC-MSE-03", Name = "Precision Wireless Mouse", Cat = 2, Buy = 42m, Sell = 79m, Min = 20, MainQty = 40, EastQty = 22, WestQty = 16, Desc = "Ergonomic multi-device mouse with MagSpeed scroll wheel.", Img = "https://images.unsplash.com/photo-1527864550417-7fd91fc51a46?w=300&auto=format&fit=crop" },
            new { Sku = "ACC-DCK-12", Name = "Thunderbolt 4 12-Port Dock", Cat = 2, Buy = 135m, Sell = 229m, Min = 12, MainQty = 5, EastQty = 3, WestQty = 1, Desc = "Dual 4K display output, 2.5GbE ethernet, and 98W host charging.", Img = "https://images.unsplash.com/photo-1625842268584-8f3296236761?w=300&auto=format&fit=crop" },
            new { Sku = "NET-SWT-24", Name = "24-Port Managed PoE+ Switch", Cat = 3, Buy = 210m, Sell = 349m, Min = 6, MainQty = 9, EastQty = 4, WestQty = 3, Desc = "Layer 2+ gigabit PoE+ rackmount switch with 4x 10G SFP+ uplinks.", Img = "https://images.unsplash.com/photo-1558494949-ef010cbdcc31?w=300&auto=format&fit=crop" },
            new { Sku = "NET-WFI-6E", Name = "Enterprise Wi-Fi 6E Access Point", Cat = 3, Buy = 125m, Sell = 215m, Min = 10, MainQty = 4, EastQty = 2, WestQty = 2, Desc = "Tri-band 6GHz ceiling-mount access point for high-density offices.", Img = "https://images.unsplash.com/photo-1544197150-b99a580bb7a8?w=300&auto=format&fit=crop" },
            new { Sku = "STR-SSD-2T", Name = "2TB Rugged Portable NVMe SSD", Cat = 4, Buy = 105m, Sell = 179m, Min = 15, MainQty = 25, EastQty = 15, WestQty = 10, Desc = "IP65 water-resistant USB 3.2 Gen 2x2 external SSD up to 2000MB/s.", Img = "https://images.unsplash.com/photo-1597872200969-2b65d56bd16b?w=300&auto=format&fit=crop" },
            new { Sku = "STR-NAS-04", Name = "4-Bay Desktop NAS Enclosure", Cat = 4, Buy = 380m, Sell = 579m, Min = 5, MainQty = 2, EastQty = 1, WestQty = 1, Desc = "Quad-core 4-bay network attached storage with dual 2.5GbE ports.", Img = "https://images.unsplash.com/photo-1563770660941-20978e870e26?w=300&auto=format&fit=crop" }
        };

        var products = new List<Product>();
        var stocks = new List<WarehouseStock>();
        var movements = new List<StockMovement>();

        foreach (var spec in productSpecs)
        {
            var total = spec.MainQty + spec.EastQty + spec.WestQty;
            var product = new Product
            {
                Sku = spec.Sku,
                Name = spec.Name,
                Description = spec.Desc,
                CategoryId = categories[spec.Cat].Id,
                PurchasePrice = spec.Buy,
                SellingPrice = spec.Sell,
                CurrentStock = total,
                MinimumStockLevel = spec.Min,
                ImageUrl = spec.Img,
                IsActive = true,
                CreatedAt = now.AddDays(-35),
                UpdatedAt = now.AddDays(-5)
            };
            products.Add(product);
        }

        await _dbContext.Products.AddRangeAsync(products, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        for (var i = 0; i < products.Count; i++)
        {
            var spec = productSpecs[i];
            var product = products[i];
            var whQuantities = new[] { spec.MainQty, spec.EastQty, spec.WestQty };

            for (var w = 0; w < warehouses.Length; w++)
            {
                var qty = whQuantities[w];
                stocks.Add(new WarehouseStock
                {
                    ProductId = product.Id,
                    WarehouseId = warehouses[w].Id,
                    Quantity = qty,
                    UpdatedAt = now.AddDays(-15)
                });

                if (qty > 0)
                {
                    movements.Add(new StockMovement
                    {
                        ProductId = product.Id,
                        WarehouseId = warehouses[w].Id,
                        MovementType = StockMovementType.StockIn,
                        QuantityChange = qty,
                        QuantityBefore = 0,
                        QuantityAfter = qty,
                        ReferenceType = "OpeningBalance",
                        Reason = "Initial warehouse stock intake",
                        UserId = adminUser.Id,
                        CreatedAt = now.AddDays(-30 + w)
                    });
                }
            }
        }

        await _dbContext.WarehouseStocks.AddRangeAsync(stocks, cancellationToken);
        await _dbContext.StockMovements.AddRangeAsync(movements, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var customers = new[]
        {
            new Customer { FullName = "Elena Rostova", Email = "elena@northstarlabs.io", Phone = "+1 (415) 555-0191", CompanyName = "Northstar Labs", Address = "500 Market St", City = "San Francisco", Country = "United States", Notes = "Preferred corporate account", IsActive = true, CreatedAt = now.AddDays(-40), UpdatedAt = now.AddDays(-40) },
            new Customer { FullName = "Marcus Vance", Email = "mvance@apexretail.com", Phone = "+1 (312) 555-0164", CompanyName = "Apex Retail Group", Address = "210 N Michigan Ave", City = "Chicago", Country = "United States", Notes = "Net-30 billing cycle", IsActive = true, CreatedAt = now.AddDays(-35), UpdatedAt = now.AddDays(-35) },
            new Customer { FullName = "Priya Nair", Email = "priya.nair@cloudbridge.dev", Phone = "+1 (206) 555-0133", CompanyName = "CloudBridge Systems", Address = "1400 5th Ave", City = "Seattle", Country = "United States", Notes = "Requires palletized delivery", IsActive = true, CreatedAt = now.AddDays(-30), UpdatedAt = now.AddDays(-30) },
            new Customer { FullName = "Daniel Ortiz", Email = "dortiz@meridianstudio.co", Phone = "+1 (512) 555-0177", CompanyName = "Meridian Design Studio", Address = "600 Congress Ave", City = "Austin", Country = "United States", IsActive = true, CreatedAt = now.AddDays(-25), UpdatedAt = now.AddDays(-25) },
            new Customer { FullName = "Hannah Kim", Email = "hannah@veritashealth.org", Phone = "+1 (617) 555-0128", CompanyName = "Veritas Health Partners", Address = "75 State St", City = "Boston", Country = "United States", IsActive = true, CreatedAt = now.AddDays(-20), UpdatedAt = now.AddDays(-20) }
        };

        await _dbContext.Customers.AddRangeAsync(customers, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Seed 6 historical & recent orders across different statuses and days for rich charts
        var orderDefs = new[]
        {
            new { Num = "ORD-2026-0001", CustIdx = 0, User = adminUser.Id, Status = OrderStatus.Delivered, DaysAgo = 26, Discount = 5m, Items = new[] { (0, 0, 4), (5, 0, 6) } },
            new { Num = "ORD-2026-0002", CustIdx = 1, User = employeeUser.Id, Status = OrderStatus.Delivered, DaysAgo = 18, Discount = 0m, Items = new[] { (1, 0, 3), (6, 0, 5) } },
            new { Num = "ORD-2026-0003", CustIdx = 2, User = adminUser.Id, Status = OrderStatus.Shipped, DaysAgo = 10, Discount = 10m, Items = new[] { (8, 1, 2), (9, 1, 3) } },
            new { Num = "ORD-2026-0004", CustIdx = 3, User = employeeUser.Id, Status = OrderStatus.Confirmed, DaysAgo = 5, Discount = 0m, Items = new[] { (3, 0, 2), (10, 0, 4) } },
            new { Num = "ORD-2026-0005", CustIdx = 4, User = adminUser.Id, Status = OrderStatus.Confirmed, DaysAgo = 2, Discount = 5m, Items = new[] { (1, 1, 2), (2, 1, 3) } },
            new { Num = "ORD-2026-0006", CustIdx = 0, User = employeeUser.Id, Status = OrderStatus.Pending, DaysAgo = 0, Discount = 0m, Items = new[] { (0, 0, 2), (7, 0, 1) } }
        };

        foreach (var def in orderDefs)
        {
            var orderDate = now.AddDays(-def.DaysAgo);
            var order = new Order
            {
                OrderNumber = def.Num,
                CustomerId = customers[def.CustIdx].Id,
                CreatedByUserId = def.User,
                Status = def.Status,
                OrderDate = orderDate,
                ConfirmedAt = def.Status is OrderStatus.Confirmed or OrderStatus.Shipped or OrderStatus.Delivered ? orderDate.AddHours(2) : null,
                Notes = "Seeded demonstration order",
                CreatedAt = orderDate,
                UpdatedAt = orderDate
            };

            foreach (var (prodIdx, whIdx, qty) in def.Items)
            {
                var p = products[prodIdx];
                order.Items.Add(new OrderItem
                {
                    ProductId = p.Id,
                    WarehouseId = warehouses[whIdx].Id,
                    Quantity = qty,
                    UnitPrice = p.SellingPrice
                });
            }

            order.RecalculateTotals(def.Discount);
            await _dbContext.Orders.AddAsync(order, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Demo data seeding completed successfully.");
    }
}
