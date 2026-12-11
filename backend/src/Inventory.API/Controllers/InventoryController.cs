using FluentValidation;
using Inventory.Application.DTOs.Inventory;
using Inventory.Application.Interfaces;
using Inventory.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;
    private readonly ICurrentUserService _currentUser;

    public InventoryController(IInventoryService inventoryService, ICurrentUserService currentUser)
    {
        _inventoryService = inventoryService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetInventory([FromQuery] InventoryQueryParams query, CancellationToken cancellationToken)
        => Ok(await _inventoryService.GetInventoryAsync(query, cancellationToken));

    [HttpGet("movements")]
    public async Task<IActionResult> GetMovements([FromQuery] StockMovementQueryParams query, CancellationToken cancellationToken)
        => Ok(await _inventoryService.GetMovementsAsync(query, cancellationToken));

    [HttpPost("stock-in")]
    public async Task<IActionResult> StockIn(
        [FromBody] StockInRequest request,
        [FromServices] IValidator<StockInRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("User identity is missing.");
        return Ok(await _inventoryService.StockInAsync(request, userId, cancellationToken));
    }

    [HttpPost("stock-out")]
    public async Task<IActionResult> StockOut(
        [FromBody] StockOutRequest request,
        [FromServices] IValidator<StockOutRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("User identity is missing.");
        return Ok(await _inventoryService.StockOutAsync(request, userId, cancellationToken));
    }

    [HttpPost("adjustments")]
    public async Task<IActionResult> Adjust(
        [FromBody] StockAdjustmentRequest request,
        [FromServices] IValidator<StockAdjustmentRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("User identity is missing.");
        return Ok(await _inventoryService.AdjustStockAsync(request, userId, cancellationToken));
    }

    [HttpPost("transfers")]
    public async Task<IActionResult> Transfer(
        [FromBody] StockTransferRequest request,
        [FromServices] IValidator<StockTransferRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("User identity is missing.");
        await _inventoryService.TransferStockAsync(request, userId, cancellationToken);
        return Ok(new { message = "Stock transfer completed successfully." });
    }
}
