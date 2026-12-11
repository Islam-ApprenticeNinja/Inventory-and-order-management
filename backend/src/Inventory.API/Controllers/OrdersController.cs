using FluentValidation;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.Interfaces;
using Inventory.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ICurrentUserService _currentUser;

    public OrdersController(IOrderService orderService, ICurrentUserService currentUser)
    {
        _orderService = orderService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] OrderQueryParams query, CancellationToken cancellationToken)
        => Ok(await _orderService.GetPagedAsync(query, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        => Ok(await _orderService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrderRequest request,
        [FromServices] IValidator<CreateOrderRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("User identity is missing.");
        var created = await _orderService.CreateAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:int}/confirm")]
    public async Task<IActionResult> Confirm(int id, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("User identity is missing.");
        return Ok(await _orderService.ConfirmAsync(id, userId, cancellationToken));
    }

    [HttpPost("{id:int}/ship")]
    public async Task<IActionResult> Ship(int id, CancellationToken cancellationToken)
        => Ok(await _orderService.ShipAsync(id, cancellationToken));

    [HttpPost("{id:int}/deliver")]
    public async Task<IActionResult> Deliver(int id, CancellationToken cancellationToken)
        => Ok(await _orderService.DeliverAsync(id, cancellationToken));

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("User identity is missing.");
        return Ok(await _orderService.CancelAsync(id, userId, cancellationToken));
    }
}
