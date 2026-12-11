using Inventory.Application.DTOs.Dashboard;
using Inventory.Application.DTOs.Inventory;
using Inventory.Application.DTOs.Orders;

namespace Inventory.Application.Interfaces;

public interface IDashboardQueryService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RevenueTrendPointDto>> GetRevenueTrendsAsync(string period, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderSummaryDto>> GetRecentOrdersAsync(int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LowStockProductDto>> GetLowStockProductsAsync(int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StockMovementDto>> GetRecentActivityAsync(int limit, CancellationToken cancellationToken = default);
    Task<ReportsOverviewDto> GetReportsOverviewAsync(CancellationToken cancellationToken = default);
    Task<GlobalSearchResultDto> GlobalSearchAsync(string query, CancellationToken cancellationToken = default);
}
