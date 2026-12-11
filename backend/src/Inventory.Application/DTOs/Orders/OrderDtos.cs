using Inventory.Domain.Enums;

namespace Inventory.Application.DTOs.Orders;

public record OrderItemDto(
    int Id,
    int ProductId,
    string ProductSku,
    string ProductName,
    int WarehouseId,
    string WarehouseName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public record OrderSummaryDto(
    int Id,
    string OrderNumber,
    int CustomerId,
    string CustomerName,
    string CustomerEmail,
    string? CustomerCompany,
    string Status,
    DateTime OrderDate,
    decimal Subtotal,
    decimal DiscountPercentage,
    decimal DiscountAmount,
    decimal GrandTotal,
    int ItemCount,
    string CreatedByName);

public record OrderDetailDto(
    int Id,
    string OrderNumber,
    int CustomerId,
    string CustomerName,
    string CustomerEmail,
    string? CustomerCompany,
    string Status,
    DateTime OrderDate,
    decimal Subtotal,
    decimal DiscountPercentage,
    decimal DiscountAmount,
    decimal GrandTotal,
    string? Notes,
    DateTime? ConfirmedAt,
    DateTime? CancelledAt,
    string CreatedByName,
    DateTime CreatedAt,
    IReadOnlyList<OrderItemDto> Items);

public record CreateOrderItemRequest(
    int ProductId,
    int? WarehouseId,
    int Quantity);

public record CreateOrderRequest(
    int CustomerId,
    decimal DiscountPercentage,
    string? Notes,
    IReadOnlyList<CreateOrderItemRequest> Items);

public record OrderQueryParams(
    string? Search = null,
    OrderStatus? Status = null,
    int? CustomerId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int Page = 1,
    int PageSize = 15);
