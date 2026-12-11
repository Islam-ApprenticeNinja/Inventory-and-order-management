using Inventory.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardQueryService _dashboardService;

    public DashboardController(IDashboardQueryService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
        => Ok(await _dashboardService.GetSummaryAsync(cancellationToken));

    [HttpGet("revenue")]
    public async Task<IActionResult> GetRevenue([FromQuery] string period = "daily", CancellationToken cancellationToken = default)
        => Ok(await _dashboardService.GetRevenueTrendsAsync(period, cancellationToken));

    [HttpGet("recent-orders")]
    public async Task<IActionResult> GetRecentOrders([FromQuery] int limit = 6, CancellationToken cancellationToken = default)
        => Ok(await _dashboardService.GetRecentOrdersAsync(limit, cancellationToken));

    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStock([FromQuery] int limit = 10, CancellationToken cancellationToken = default)
        => Ok(await _dashboardService.GetLowStockProductsAsync(limit, cancellationToken));

    [HttpGet("recent-activity")]
    public async Task<IActionResult> GetRecentActivity([FromQuery] int limit = 10, CancellationToken cancellationToken = default)
        => Ok(await _dashboardService.GetRecentActivityAsync(limit, cancellationToken));

    [HttpGet("search")]
    public async Task<IActionResult> GlobalSearch([FromQuery] string q = "", CancellationToken cancellationToken = default)
        => Ok(await _dashboardService.GlobalSearchAsync(q, cancellationToken));
}
