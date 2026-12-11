using Inventory.Application.Common;
using Inventory.Application.DTOs.Inventory;
using Inventory.Application.Interfaces;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Application.Services;

public interface IInventoryService
{
    Task<PagedResult<WarehouseStockItemDto>> GetInventoryAsync(InventoryQueryParams query, CancellationToken cancellationToken = default);
    Task<PagedResult<StockMovementDto>> GetMovementsAsync(StockMovementQueryParams query, CancellationToken cancellationToken = default);
    Task<WarehouseStockItemDto> StockInAsync(StockInRequest request, int userId, CancellationToken cancellationToken = default);
    Task<WarehouseStockItemDto> StockOutAsync(StockOutRequest request, int userId, CancellationToken cancellationToken = default);
    Task<WarehouseStockItemDto> AdjustStockAsync(StockAdjustmentRequest request, int userId, CancellationToken cancellationToken = default);
    Task TransferStockAsync(StockTransferRequest request, int userId, CancellationToken cancellationToken = default);
}

public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IProductRepository _productRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IUnitOfWork _unitOfWork;

    public InventoryService(
        IInventoryRepository inventoryRepository,
        IProductRepository productRepository,
        IWarehouseRepository warehouseRepository,
        IUnitOfWork unitOfWork)
    {
        _inventoryRepository = inventoryRepository;
        _productRepository = productRepository;
        _warehouseRepository = warehouseRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<WarehouseStockItemDto>> GetInventoryAsync(InventoryQueryParams query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var paged = await _inventoryRepository.GetPagedInventoryAsync(
            query.Search,
            query.WarehouseId,
            query.CategoryId,
            query.LowStockOnly,
            page,
            pageSize,
            cancellationToken);

        return new PagedResult<WarehouseStockItemDto>
        {
            Items = paged.Items.Select(MapStockToDto).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<PagedResult<StockMovementDto>> GetMovementsAsync(StockMovementQueryParams query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var paged = await _inventoryRepository.GetPagedMovementsAsync(
            query.ProductId,
            query.WarehouseId,
            query.MovementType,
            page,
            pageSize,
            cancellationToken);

        return new PagedResult<StockMovementDto>
        {
            Items = paged.Items.Select(MapMovementToDto).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<WarehouseStockItemDto> StockInAsync(StockInRequest request, int userId, CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var product = await _productRepository.GetByIdWithDetailsAsync(request.ProductId, ct)
                ?? throw new NotFoundException(nameof(Product), request.ProductId);
            var warehouse = await _warehouseRepository.GetByIdAsync(request.WarehouseId, ct)
                ?? throw new NotFoundException(nameof(Warehouse), request.WarehouseId);

            if (!warehouse.IsActive)
            {
                throw new ConflictException($"Warehouse '{warehouse.Name}' is inactive.");
            }

            var stock = await _inventoryRepository.GetWarehouseStockAsync(product.Id, warehouse.Id, ct);
            var now = DateTime.UtcNow;
            int before;

            if (stock is null)
            {
                before = 0;
                stock = new WarehouseStock
                {
                    ProductId = product.Id,
                    Product = product,
                    WarehouseId = warehouse.Id,
                    Warehouse = warehouse,
                    Quantity = request.Quantity,
                    UpdatedAt = now
                };
                await _inventoryRepository.AddWarehouseStockAsync(stock, ct);
            }
            else
            {
                before = stock.Quantity;
                stock.Increase(request.Quantity);
            }

            product.AdjustTotalStock(request.Quantity);

            await _inventoryRepository.AddStockMovementAsync(new StockMovement
            {
                ProductId = product.Id,
                WarehouseId = warehouse.Id,
                MovementType = StockMovementType.StockIn,
                QuantityChange = request.Quantity,
                QuantityBefore = before,
                QuantityAfter = stock.Quantity,
                ReferenceType = "ManualStockIn",
                Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Manual stock intake" : request.Reason.Trim(),
                UserId = userId,
                CreatedAt = now
            }, ct);

            await _unitOfWork.SaveChangesAsync(ct);
            return MapStockToDto(stock);
        }, cancellationToken);
    }

    public async Task<WarehouseStockItemDto> StockOutAsync(StockOutRequest request, int userId, CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var product = await _productRepository.GetByIdWithDetailsAsync(request.ProductId, ct)
                ?? throw new NotFoundException(nameof(Product), request.ProductId);
            var warehouse = await _warehouseRepository.GetByIdAsync(request.WarehouseId, ct)
                ?? throw new NotFoundException(nameof(Warehouse), request.WarehouseId);

            var stock = await _inventoryRepository.GetWarehouseStockAsync(product.Id, warehouse.Id, ct);
            var before = stock?.Quantity ?? 0;

            if (stock is null || before < request.Quantity)
            {
                throw new InsufficientStockException(
                    $"Insufficient stock for '{product.Name}' in warehouse '{warehouse.Name}'. Available: {before}, requested: {request.Quantity}.");
            }

            stock.Decrease(request.Quantity);
            product.AdjustTotalStock(-request.Quantity);

            await _inventoryRepository.AddStockMovementAsync(new StockMovement
            {
                ProductId = product.Id,
                WarehouseId = warehouse.Id,
                MovementType = StockMovementType.StockOut,
                QuantityChange = -request.Quantity,
                QuantityBefore = before,
                QuantityAfter = stock.Quantity,
                ReferenceType = "ManualStockOut",
                Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Manual stock removal" : request.Reason.Trim(),
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            }, ct);

            await _unitOfWork.SaveChangesAsync(ct);
            return MapStockToDto(stock);
        }, cancellationToken);
    }

    public async Task<WarehouseStockItemDto> AdjustStockAsync(StockAdjustmentRequest request, int userId, CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var product = await _productRepository.GetByIdWithDetailsAsync(request.ProductId, ct)
                ?? throw new NotFoundException(nameof(Product), request.ProductId);
            var warehouse = await _warehouseRepository.GetByIdAsync(request.WarehouseId, ct)
                ?? throw new NotFoundException(nameof(Warehouse), request.WarehouseId);

            var stock = await _inventoryRepository.GetWarehouseStockAsync(product.Id, warehouse.Id, ct);
            var now = DateTime.UtcNow;
            var before = stock?.Quantity ?? 0;
            int delta;

            if (stock is null)
            {
                delta = request.NewQuantity;
                stock = new WarehouseStock
                {
                    ProductId = product.Id,
                    Product = product,
                    WarehouseId = warehouse.Id,
                    Warehouse = warehouse,
                    Quantity = request.NewQuantity,
                    UpdatedAt = now
                };
                await _inventoryRepository.AddWarehouseStockAsync(stock, ct);
            }
            else
            {
                delta = stock.SetQuantity(request.NewQuantity);
            }

            product.AdjustTotalStock(delta);

            await _inventoryRepository.AddStockMovementAsync(new StockMovement
            {
                ProductId = product.Id,
                WarehouseId = warehouse.Id,
                MovementType = StockMovementType.Adjustment,
                QuantityChange = delta,
                QuantityBefore = before,
                QuantityAfter = stock.Quantity,
                ReferenceType = "StockAdjustment",
                Reason = request.Reason.Trim(),
                UserId = userId,
                CreatedAt = now
            }, ct);

            await _unitOfWork.SaveChangesAsync(ct);
            return MapStockToDto(stock);
        }, cancellationToken);
    }

    public async Task TransferStockAsync(StockTransferRequest request, int userId, CancellationToken cancellationToken = default)
    {
        if (request.SourceWarehouseId == request.DestinationWarehouseId)
        {
            throw new ValidationDomainException("Source and destination warehouses must be different.");
        }

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var product = await _productRepository.GetByIdAsync(request.ProductId, ct)
                ?? throw new NotFoundException(nameof(Product), request.ProductId);
            var sourceWarehouse = await _warehouseRepository.GetByIdAsync(request.SourceWarehouseId, ct)
                ?? throw new NotFoundException(nameof(Warehouse), request.SourceWarehouseId);
            var destWarehouse = await _warehouseRepository.GetByIdAsync(request.DestinationWarehouseId, ct)
                ?? throw new NotFoundException(nameof(Warehouse), request.DestinationWarehouseId);

            if (!destWarehouse.IsActive)
            {
                throw new ConflictException($"Destination warehouse '{destWarehouse.Name}' is inactive.");
            }

            var sourceStock = await _inventoryRepository.GetWarehouseStockAsync(product.Id, sourceWarehouse.Id, ct);
            var sourceBefore = sourceStock?.Quantity ?? 0;
            if (sourceStock is null || sourceBefore < request.Quantity)
            {
                throw new InsufficientStockException(
                    $"Insufficient stock in '{sourceWarehouse.Name}' for '{product.Name}'. Available: {sourceBefore}, requested: {request.Quantity}.");
            }

            var destStock = await _inventoryRepository.GetWarehouseStockAsync(product.Id, destWarehouse.Id, ct);
            var destBefore = destStock?.Quantity ?? 0;
            var now = DateTime.UtcNow;

            sourceStock.Decrease(request.Quantity);

            if (destStock is null)
            {
                destStock = new WarehouseStock
                {
                    ProductId = product.Id,
                    WarehouseId = destWarehouse.Id,
                    Quantity = request.Quantity,
                    UpdatedAt = now
                };
                await _inventoryRepository.AddWarehouseStockAsync(destStock, ct);
            }
            else
            {
                destStock.Increase(request.Quantity);
            }

            var reason = string.IsNullOrWhiteSpace(request.Reason)
                ? $"Transfer from {sourceWarehouse.Code} to {destWarehouse.Code}"
                : request.Reason.Trim();

            await _inventoryRepository.AddStockMovementAsync(new StockMovement
            {
                ProductId = product.Id,
                WarehouseId = sourceWarehouse.Id,
                RelatedWarehouseId = destWarehouse.Id,
                MovementType = StockMovementType.TransferOut,
                QuantityChange = -request.Quantity,
                QuantityBefore = sourceBefore,
                QuantityAfter = sourceStock.Quantity,
                ReferenceType = "WarehouseTransfer",
                Reason = reason,
                UserId = userId,
                CreatedAt = now
            }, ct);

            await _inventoryRepository.AddStockMovementAsync(new StockMovement
            {
                ProductId = product.Id,
                WarehouseId = destWarehouse.Id,
                RelatedWarehouseId = sourceWarehouse.Id,
                MovementType = StockMovementType.TransferIn,
                QuantityChange = request.Quantity,
                QuantityBefore = destBefore,
                QuantityAfter = destStock.Quantity,
                ReferenceType = "WarehouseTransfer",
                Reason = reason,
                UserId = userId,
                CreatedAt = now
            }, ct);

            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);
    }

    private static WarehouseStockItemDto MapStockToDto(WarehouseStock ws) => new(
        ws.Id,
        ws.ProductId,
        ws.Product?.Sku ?? string.Empty,
        ws.Product?.Name ?? string.Empty,
        ws.Product?.Category?.Name ?? string.Empty,
        ws.WarehouseId,
        ws.Warehouse?.Code ?? string.Empty,
        ws.Warehouse?.Name ?? string.Empty,
        ws.Quantity,
        ws.Product?.MinimumStockLevel ?? 0,
        ws.Product?.CurrentStock ?? 0,
        ws.Product?.IsLowStock ?? false,
        ws.Product?.SellingPrice ?? 0m,
        ws.UpdatedAt);

    private static StockMovementDto MapMovementToDto(StockMovement sm) => new(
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
        sm.CreatedAt);
}
