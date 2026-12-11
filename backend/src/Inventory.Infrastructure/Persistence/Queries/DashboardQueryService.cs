using System.Globalization;
using Inventory.Application.DTOs.Dashboard;
using Inventory.Application.DTOs.Inventory;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.Interfaces;
using Inventory.Application.Services;
using Inventory.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Queries;

public class DashboardQueryService : IDashboardQueryService
{
    private readonly InventoryDbContext _dbContext;

    public DashboardQueryService(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var totalProducts = await _dbContext.Products.CountAsync(cancellationToken);
        var activeProducts = await _dbContext.Products.CountAsync(p => p.IsActive, cancellationToken);
        var lowStockItems = await _dbContext.Products.CountAsync(p => p.IsActive && p.CurrentStock <= p.MinimumStockLevel, cancellationToken);
        var inventoryValuation = await _dbContext.Products
            .Where(p => p.IsActive)
            .Select(p => p.CurrentStock * p.SellingPrice)
            .SumAsync(cancellationToken);

        var totalOrders = await _dbContext.Orders.CountAsync(cancellationToken);
        var pendingOrders = await _dbContext.Orders.CountAsync(o => o.Status == OrderStatus.Pending, cancellationToken);
        var totalRevenue = await _dbContext.Orders
            .Where(o => o.Status != OrderStatus.Cancelled)
            .SumAsync(o => o.GrandTotal, cancellationToken);

        return new DashboardSummaryDto(
            totalProducts,
            activeProducts,
            totalOrders,
            pendingOrders,
            Math.Round(totalRevenue, 2),
            lowStockItems,
            Math.Round(inventoryValuation, 2));
    }

    public async Task<IReadOnlyList<RevenueTrendPointDto>> GetRevenueTrendsAsync(string period, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var normalized = period?.Trim().ToLowerInvariant() ?? "daily";

        var orders = await _dbContext.Orders
            .AsNoTracking()
            .Where(o => o.Status != OrderStatus.Cancelled)
            .Select(o => new { o.OrderDate, o.GrandTotal })
            .ToListAsync(cancellationToken);

        if (normalized == "monthly")
        {
            var points = new List<RevenueTrendPointDto>();
            for (var i = 5; i >= 0; i--)
            {
                var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-i);
                var monthEnd = monthStart.AddMonths(1);
                var matched = orders.Where(o => o.OrderDate >= monthStart && o.OrderDate < monthEnd).ToList();
                points.Add(new RevenueTrendPointDto(
                    monthStart.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                    Math.Round(matched.Sum(m => m.GrandTotal), 2),
                    matched.Count));
            }
            return points;
        }

        if (normalized == "weekly")
        {
            var points = new List<RevenueTrendPointDto>();
            var startOfCurrentWeek = now.Date.AddDays(-(int)now.DayOfWeek);
            for (var i = 7; i >= 0; i--)
            {
                var weekStart = startOfCurrentWeek.AddDays(-7 * i);
                var weekEnd = weekStart.AddDays(7);
                var matched = orders.Where(o => o.OrderDate >= weekStart && o.OrderDate < weekEnd).ToList();
                points.Add(new RevenueTrendPointDto(
                    $"Wk {weekStart:MMM dd}",
                    Math.Round(matched.Sum(m => m.GrandTotal), 2),
                    matched.Count));
            }
            return points;
        }

        // Default: daily (last 14 days)
        var dailyPoints = new List<RevenueTrendPointDto>();
        for (var i = 13; i >= 0; i--)
        {
            var day = now.Date.AddDays(-i);
            var nextDay = day.AddDays(1);
            var matched = orders.Where(o => o.OrderDate >= day && o.OrderDate < nextDay).ToList();
            dailyPoints.Add(new RevenueTrendPointDto(
                day.ToString("MMM dd", CultureInfo.InvariantCulture),
                Math.Round(matched.Sum(m => m.GrandTotal), 2),
                matched.Count));
        }

        return dailyPoints;
    }

    public async Task<IReadOnlyList<OrderSummaryDto>> GetRecentOrdersAsync(int limit, CancellationToken cancellationToken = default)
    {
        var take = Math.Clamp(limit, 1, 50);
        var orders = await _dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.CreatedByUser)
            .Include(o => o.Items)
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

        return orders.Select(OrderService.MapSummary).ToList();
    }

    public async Task<IReadOnlyList<LowStockProductDto>> GetLowStockProductsAsync(int limit, CancellationToken cancellationToken = default)
    {
        var take = Math.Clamp(limit, 1, 50);
        var products = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.CurrentStock <= p.MinimumStockLevel)
            .OrderBy(p => p.CurrentStock)
            .ThenBy(p => p.Name)
            .Take(take)
            .ToListAsync(cancellationToken);

        return products.Select(p => new LowStockProductDto(
            p.Id,
            p.Sku,
            p.Name,
            p.Category?.Name ?? string.Empty,
            p.CurrentStock,
            p.MinimumStockLevel,
            p.CurrentStock == 0 ? "Out of Stock" : "Low Stock")).ToList();
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetRecentActivityAsync(int limit, CancellationToken cancellationToken = default)
    {
        var take = Math.Clamp(limit, 1, 50);
        var movements = await _dbContext.StockMovements
            .AsNoTracking()
            .Include(sm => sm.Product)
            .Include(sm => sm.Warehouse)
            .Include(sm => sm.RelatedWarehouse)
            .Include(sm => sm.User)
            .OrderByDescending(sm => sm.CreatedAt)
            .ThenByDescending(sm => sm.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

        return movements.Select(sm => new StockMovementDto(
            sm.Id,
            sm.ProductId,
            sm.Product?.Sku ?? string.Empty,
            sm.Product?.Name ?? string.Empty,
            sm.WarehouseId,
            sm.Warehouse?.Name ?? string.Empty,
            sm.RelatedWarehouseId,
            sm.RelatedWarehouse?.Name,
            sm.MovementType.ToString(),
            sm.QuantityChange,
            sm.QuantityBefore,
            sm.QuantityAfter,
            sm.ReferenceType,
            sm.ReferenceId,
            sm.Reason,
            sm.UserId,
            sm.User?.FullName ?? string.Empty,
            sm.CreatedAt)).ToList();
    }

    public async Task<ReportsOverviewDto> GetReportsOverviewAsync(CancellationToken cancellationToken = default)
    {
        var products = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .ToListAsync(cancellationToken);

        var orderItems = await _dbContext.OrderItems
            .AsNoTracking()
            .Include(oi => oi.Order)
            .Include(oi => oi.Product)
                .ThenInclude(p => p!.Category)
            .Where(oi => oi.Order!.Status != OrderStatus.Cancelled)
            .ToListAsync(cancellationToken);

        var totalRecognizedRevenue = await _dbContext.Orders
            .Where(o => o.Status != OrderStatus.Cancelled)
            .SumAsync(o => o.GrandTotal, cancellationToken);

        var totalInventoryValuation = products.Sum(p => p.CurrentStock * p.SellingPrice);
        var totalInventoryCost = products.Sum(p => p.CurrentStock * p.PurchasePrice);

        var bestSelling = orderItems
            .GroupBy(oi => new { oi.ProductId, Sku = oi.Product!.Sku, Name = oi.Product.Name })
            .Select(g => new BestSellingProductDto(
                g.Key.ProductId,
                g.Key.Sku,
                g.Key.Name,
                g.Sum(x => x.Quantity),
                Math.Round(g.Sum(x => x.LineTotal), 2)))
            .OrderByDescending(x => x.Revenue)
            .Take(10)
            .ToList();

        var salesByCategory = orderItems
            .GroupBy(oi => oi.Product?.Category?.Name ?? "Uncategorized")
            .ToDictionary(g => g.Key, g => Math.Round(g.Sum(x => x.LineTotal), 2));

        var categoryBreakdown = products
            .GroupBy(p => p.Category?.Name ?? "Uncategorized")
            .Select(g => new CategoryBreakdownDto(
                g.Key,
                g.Count(),
                g.Sum(p => p.CurrentStock),
                Math.Round(g.Sum(p => p.CurrentStock * p.SellingPrice), 2),
                salesByCategory.GetValueOrDefault(g.Key, 0m)))
            .OrderByDescending(c => c.Valuation)
            .ToList();

        var warehouseStocks = await _dbContext.WarehouseStocks
            .AsNoTracking()
            .Include(ws => ws.Warehouse)
            .Include(ws => ws.Product)
            .ToListAsync(cancellationToken);

        var warehouseValuation = warehouseStocks
            .GroupBy(ws => new { ws.WarehouseId, Code = ws.Warehouse!.Code, Name = ws.Warehouse.Name })
            .Select(g => new WarehouseValuationDto(
                g.Key.WarehouseId,
                g.Key.Code,
                g.Key.Name,
                g.Sum(x => x.Quantity),
                Math.Round(g.Sum(x => x.Quantity * x.Product!.SellingPrice), 2)))
            .OrderByDescending(w => w.Valuation)
            .ToList();

        var movementSummary = await _dbContext.StockMovements
            .AsNoTracking()
            .GroupBy(sm => sm.MovementType)
            .Select(g => new MovementSummaryDto(
                g.Key.ToString(),
                g.Count(),
                g.Sum(x => x.QuantityChange)))
            .ToListAsync(cancellationToken);

        return new ReportsOverviewDto(
            Math.Round(totalRecognizedRevenue, 2),
            Math.Round(totalInventoryValuation, 2),
            Math.Round(totalInventoryCost, 2),
            bestSelling,
            categoryBreakdown,
            warehouseValuation,
            movementSummary);
    }

    public async Task<GlobalSearchResultDto> GlobalSearchAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return new GlobalSearchResultDto(Array.Empty<GlobalSearchItemDto>());
        }

        var term = query.Trim().ToLower();
        var results = new List<GlobalSearchItemDto>();

        var products = await _dbContext.Products
            .AsNoTracking()
            .Where(p => p.Name.ToLower().Contains(term) || p.Sku.ToLower().Contains(term))
            .Take(5)
            .Select(p => new GlobalSearchItemDto("Product", p.Id, p.Name, $"{p.Sku} · Stock: {p.CurrentStock}", "/products"))
            .ToListAsync(cancellationToken);

        var orders = await _dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Where(o => o.OrderNumber.ToLower().Contains(term) || o.Customer!.FullName.ToLower().Contains(term))
            .Take(5)
            .Select(o => new GlobalSearchItemDto("Order", o.Id, o.OrderNumber, $"{o.Customer!.FullName} · {o.Status}", $"/orders/{o.Id}"))
            .ToListAsync(cancellationToken);

        var customers = await _dbContext.Customers
            .AsNoTracking()
            .Where(c => c.FullName.ToLower().Contains(term) || c.Email.ToLower().Contains(term) || (c.CompanyName != null && c.CompanyName.ToLower().Contains(term)))
            .Take(5)
            .Select(c => new GlobalSearchItemDto("Customer", c.Id, c.FullName, c.CompanyName ?? c.Email, "/customers"))
            .ToListAsync(cancellationToken);

        results.AddRange(products);
        results.AddRange(orders);
        results.AddRange(customers);

        return new GlobalSearchResultDto(results);
    }
}
