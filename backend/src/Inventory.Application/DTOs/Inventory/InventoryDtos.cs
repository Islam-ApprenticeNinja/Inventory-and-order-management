using Inventory.Domain.Enums;

namespace Inventory.Application.DTOs.Inventory;

public record WarehouseStockItemDto(
    int Id,
    int ProductId,
    string Sku,
    string ProductName,
    string CategoryName,
    int WarehouseId,
    string WarehouseCode,
    string WarehouseName,
    int Quantity,
    int MinimumStockLevel,
    int TotalProductStock,
    bool IsLowStock,
    decimal SellingPrice,
    DateTime UpdatedAt);

public record StockMovementDto(
    int Id,
    int ProductId,
    string Sku,
    string ProductName,
    int WarehouseId,
    string WarehouseName,
    int? RelatedWarehouseId,
    string? RelatedWarehouseName,
    string MovementType,
    int QuantityChange,
    int QuantityBefore,
    int QuantityAfter,
    string? ReferenceType,
    int? ReferenceId,
    string? Reason,
    int UserId,
    string UserName,
    DateTime CreatedAt);

public record StockInRequest(
    int ProductId,
    int WarehouseId,
    int Quantity,
    string? Reason);

public record StockOutRequest(
    int ProductId,
    int WarehouseId,
    int Quantity,
    string? Reason);

public record StockAdjustmentRequest(
    int ProductId,
    int WarehouseId,
    int NewQuantity,
    string Reason);

public record StockTransferRequest(
    int ProductId,
    int SourceWarehouseId,
    int DestinationWarehouseId,
    int Quantity,
    string? Reason);

public record InventoryQueryParams(
    string? Search = null,
    int? WarehouseId = null,
    int? CategoryId = null,
    bool? LowStockOnly = null,
    int Page = 1,
    int PageSize = 15);

public record StockMovementQueryParams(
    int? ProductId = null,
    int? WarehouseId = null,
    StockMovementType? MovementType = null,
    int Page = 1,
    int PageSize = 20);
