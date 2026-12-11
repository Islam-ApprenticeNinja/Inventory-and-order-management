using Inventory.Application.Common;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.Interfaces;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Application.Services;

public interface IOrderService
{
    Task<PagedResult<OrderSummaryDto>> GetPagedAsync(OrderQueryParams query, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> CreateAsync(CreateOrderRequest request, int userId, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> ConfirmAsync(int id, int userId, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> ShipAsync(int id, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> DeliverAsync(int id, CancellationToken cancellationToken = default);
    Task<OrderDetailDto> CancelAsync(int id, int userId, CancellationToken cancellationToken = default);
}

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IProductRepository _productRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public OrderService(
        IOrderRepository orderRepository,
        ICustomerRepository customerRepository,
        IProductRepository productRepository,
        IWarehouseRepository warehouseRepository,
        IInventoryRepository inventoryRepository,
        IUnitOfWork unitOfWork)
    {
        _orderRepository = orderRepository;
        _customerRepository = customerRepository;
        _productRepository = productRepository;
        _warehouseRepository = warehouseRepository;
        _inventoryRepository = inventoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<OrderSummaryDto>> GetPagedAsync(OrderQueryParams query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var paged = await _orderRepository.GetPagedAsync(
            query.Search,
            query.Status,
            query.CustomerId,
            query.FromDate,
            query.ToDate,
            page,
            pageSize,
            cancellationToken);

        return new PagedResult<OrderSummaryDto>
        {
            Items = paged.Items.Select(MapSummary).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<OrderDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), id);
        return MapDetail(order);
    }

    public async Task<OrderDetailDto> CreateAsync(CreateOrderRequest request, int userId, CancellationToken cancellationToken = default)
    {
        if (request.Items.Count == 0)
        {
            throw new ValidationDomainException("An order must contain at least one item.");
        }

        var customer = await _customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new NotFoundException(nameof(Customer), request.CustomerId);

        if (!customer.IsActive)
        {
            throw new ConflictException($"Customer '{customer.FullName}' is inactive and cannot place new orders.");
        }

        var defaultWarehouse = await _warehouseRepository.GetDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("No active default warehouse is configured.");

        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = (await _productRepository.GetByIdsAsync(productIds, cancellationToken))
            .ToDictionary(p => p.Id);

        foreach (var pid in productIds)
        {
            if (!products.TryGetValue(pid, out var prod))
            {
                throw new NotFoundException(nameof(Product), pid);
            }
            if (!prod.IsActive)
            {
                throw new ConflictException($"Product '{prod.Name}' (SKU: {prod.Sku}) is inactive and cannot be ordered.");
            }
        }

        // Normalize warehouse IDs and merge duplicate (ProductId, WarehouseId) lines cleanly
        var normalizedLines = request.Items
            .Select(i => new
            {
                i.ProductId,
                WarehouseId = i.WarehouseId ?? defaultWarehouse.Id,
                i.Quantity
            })
            .GroupBy(x => (x.ProductId, x.WarehouseId))
            .Select(g => new
            {
                g.Key.ProductId,
                g.Key.WarehouseId,
                Quantity = g.Sum(x => x.Quantity)
            })
            .ToList();

        // Validate warehouse existence & stock availability before creating order
        foreach (var line in normalizedLines)
        {
            var warehouse = await _warehouseRepository.GetByIdAsync(line.WarehouseId, cancellationToken)
                ?? throw new NotFoundException(nameof(Warehouse), line.WarehouseId);

            if (!warehouse.IsActive)
            {
                throw new ConflictException($"Warehouse '{warehouse.Name}' is inactive.");
            }

            var stock = await _inventoryRepository.GetWarehouseStockAsync(line.ProductId, line.WarehouseId, cancellationToken);
            var available = stock?.Quantity ?? 0;
            if (available < line.Quantity)
            {
                var prod = products[line.ProductId];
                throw new InsufficientStockException(
                    $"Insufficient stock for '{prod.Name}' (SKU: {prod.Sku}) in warehouse '{warehouse.Name}'. Available: {available}, requested: {line.Quantity}.");
            }
        }

        var now = DateTime.UtcNow;
        var orderNumber = await _orderRepository.GenerateNextOrderNumberAsync(cancellationToken);

        var order = new Order
        {
            OrderNumber = orderNumber,
            CustomerId = customer.Id,
            CreatedByUserId = userId,
            Status = OrderStatus.Pending,
            OrderDate = now,
            Notes = request.Notes?.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var line in normalizedLines)
        {
            var prod = products[line.ProductId];
            order.Items.Add(new OrderItem
            {
                ProductId = prod.Id,
                WarehouseId = line.WarehouseId,
                Quantity = line.Quantity,
                UnitPrice = prod.SellingPrice // Always compute pricing server-side
            });
        }

        order.RecalculateTotals(request.DiscountPercentage);

        await _orderRepository.AddAsync(order, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await _orderRepository.GetByIdWithDetailsAsync(order.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), order.Id);
        return MapDetail(created);
    }

    public async Task<OrderDetailDto> ConfirmAsync(int id, int userId, CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var order = await _orderRepository.GetByIdWithDetailsAsync(id, ct)
                ?? throw new NotFoundException(nameof(Order), id);

            if (order.Status != OrderStatus.Pending)
            {
                throw new ConflictException($"Only pending orders can be confirmed. Current status: {order.Status}.");
            }

            // Validate and deduct stock for each item atomically
            var groupedItems = order.Items.GroupBy(i => (i.ProductId, i.WarehouseId));
            var now = DateTime.UtcNow;

            foreach (var group in groupedItems)
            {
                var requiredQty = group.Sum(i => i.Quantity);
                var product = group.First().Product
                    ?? await _productRepository.GetByIdAsync(group.Key.ProductId, ct)
                    ?? throw new NotFoundException(nameof(Product), group.Key.ProductId);

                var stock = await _inventoryRepository.GetWarehouseStockAsync(group.Key.ProductId, group.Key.WarehouseId, ct);
                var available = stock?.Quantity ?? 0;

                if (stock is null || available < requiredQty)
                {
                    throw new InsufficientStockException(
                        $"Insufficient stock to confirm order '{order.OrderNumber}' for '{product.Name}' (SKU: {product.Sku}). Available: {available}, required: {requiredQty}.");
                }

                stock.Decrease(requiredQty);
                product.AdjustTotalStock(-requiredQty);

                await _inventoryRepository.AddStockMovementAsync(new StockMovement
                {
                    ProductId = product.Id,
                    WarehouseId = group.Key.WarehouseId,
                    MovementType = StockMovementType.OrderDeduction,
                    QuantityChange = -requiredQty,
                    QuantityBefore = available,
                    QuantityAfter = stock.Quantity,
                    ReferenceType = "Order",
                    ReferenceId = order.Id,
                    Reason = $"Order {order.OrderNumber} confirmed",
                    UserId = userId,
                    CreatedAt = now
                }, ct);
            }

            order.Confirm();
            await _unitOfWork.SaveChangesAsync(ct);

            var updated = await _orderRepository.GetByIdWithDetailsAsync(order.Id, ct)!;
            return MapDetail(updated!);
        }, cancellationToken);
    }

    public async Task<OrderDetailDto> ShipAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), id);

        order.MarkShipped();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapDetail(order);
    }

    public async Task<OrderDetailDto> DeliverAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), id);

        order.MarkDelivered();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapDetail(order);
    }

    public async Task<OrderDetailDto> CancelAsync(int id, int userId, CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var order = await _orderRepository.GetByIdWithDetailsAsync(id, ct)
                ?? throw new NotFoundException(nameof(Order), id);

            var requiresStockRestoration = order.Cancel();

            if (requiresStockRestoration)
            {
                var now = DateTime.UtcNow;
                foreach (var group in order.Items.GroupBy(i => (i.ProductId, i.WarehouseId)))
                {
                    var restoreQty = group.Sum(i => i.Quantity);
                    var product = group.First().Product
                        ?? await _productRepository.GetByIdAsync(group.Key.ProductId, ct)
                        ?? throw new NotFoundException(nameof(Product), group.Key.ProductId);

                    var stock = await _inventoryRepository.GetWarehouseStockAsync(group.Key.ProductId, group.Key.WarehouseId, ct);
                    var before = stock?.Quantity ?? 0;

                    if (stock is null)
                    {
                        stock = new WarehouseStock
                        {
                            ProductId = product.Id,
                            WarehouseId = group.Key.WarehouseId,
                            Quantity = restoreQty,
                            UpdatedAt = now
                        };
                        await _inventoryRepository.AddWarehouseStockAsync(stock, ct);
                    }
                    else
                    {
                        stock.Increase(restoreQty);
                    }

                    product.AdjustTotalStock(restoreQty);

                    await _inventoryRepository.AddStockMovementAsync(new StockMovement
                    {
                        ProductId = product.Id,
                        WarehouseId = group.Key.WarehouseId,
                        MovementType = StockMovementType.OrderRestoration,
                        QuantityChange = restoreQty,
                        QuantityBefore = before,
                        QuantityAfter = stock.Quantity,
                        ReferenceType = "Order",
                        ReferenceId = order.Id,
                        Reason = $"Order {order.OrderNumber} cancelled - stock restored",
                        UserId = userId,
                        CreatedAt = now
                    }, ct);
                }
            }

            await _unitOfWork.SaveChangesAsync(ct);
            var updated = await _orderRepository.GetByIdWithDetailsAsync(order.Id, ct)!;
            return MapDetail(updated!);
        }, cancellationToken);
    }

    public static OrderSummaryDto MapSummary(Order o) => new(
        o.Id,
        o.OrderNumber,
        o.CustomerId,
        o.Customer?.FullName ?? string.Empty,
        o.Customer?.Email ?? string.Empty,
        o.Customer?.CompanyName,
        o.Status.ToString(),
        o.OrderDate,
        o.Subtotal,
        o.DiscountPercentage,
        o.DiscountAmount,
        o.GrandTotal,
        o.Items.Count,
        o.CreatedByUser?.FullName ?? string.Empty);

    public static OrderDetailDto MapDetail(Order o) => new(
        o.Id,
        o.OrderNumber,
        o.CustomerId,
        o.Customer?.FullName ?? string.Empty,
        o.Customer?.Email ?? string.Empty,
        o.Customer?.CompanyName,
        o.Status.ToString(),
        o.OrderDate,
        o.Subtotal,
        o.DiscountPercentage,
        o.DiscountAmount,
        o.GrandTotal,
        o.Notes,
        o.ConfirmedAt,
        o.CancelledAt,
        o.CreatedByUser?.FullName ?? string.Empty,
        o.CreatedAt,
        o.Items.Select(i => new OrderItemDto(
            i.Id,
            i.ProductId,
            i.Product?.Sku ?? string.Empty,
            i.Product?.Name ?? string.Empty,
            i.WarehouseId,
            i.Warehouse?.Name ?? string.Empty,
            i.Quantity,
            i.UnitPrice,
            i.LineTotal)).ToList());
}
