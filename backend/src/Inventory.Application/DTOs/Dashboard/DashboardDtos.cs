using Inventory.Application.DTOs.Inventory;
using Inventory.Application.DTOs.Orders;

namespace Inventory.Application.DTOs.Dashboard;

public record DashboardSummaryDto(
    int TotalProducts,
    int ActiveProducts,
    int TotalOrders,
    int PendingOrders,
    decimal TotalRevenue,
    int LowStockItems,
    decimal InventoryValuation);

public record RevenueTrendPointDto(
    string Label,
    decimal Revenue,
    int OrdersCount);

public record LowStockProductDto(
    int Id,
    string Sku,
    string Name,
    string CategoryName,
    int CurrentStock,
    int MinimumStockLevel,
    string StockStatus);

public record BestSellingProductDto(
    int ProductId,
    string Sku,
    string Name,
    int UnitsSold,
    decimal Revenue);

public record CategoryBreakdownDto(
    string CategoryName,
    int ProductCount,
    int TotalUnits,
    decimal Valuation,
    decimal SalesRevenue);

public record WarehouseValuationDto(
    int WarehouseId,
    string WarehouseCode,
    string WarehouseName,
    int TotalUnits,
    decimal Valuation);

public record MovementSummaryDto(
    string MovementType,
    int EventCount,
    int TotalUnitsDelta);

public record ReportsOverviewDto(
    decimal TotalRecognizedRevenue,
    decimal TotalInventoryValuation,
    decimal TotalInventoryCost,
    IReadOnlyList<BestSellingProductDto> BestSellingProducts,
    IReadOnlyList<CategoryBreakdownDto> CategoryBreakdown,
    IReadOnlyList<WarehouseValuationDto> WarehouseValuation,
    IReadOnlyList<MovementSummaryDto> MovementSummary);

public record GlobalSearchResultDto(
    IReadOnlyList<GlobalSearchItemDto> Items);

public record GlobalSearchItemDto(
    string Kind,
    int Id,
    string Title,
    string Subtitle,
    string Route);
