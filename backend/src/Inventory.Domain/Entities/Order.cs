using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

public class Order
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public decimal Subtotal { get; set; }
    public decimal DiscountPercentage { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public string? Notes { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    public void RecalculateTotals(decimal discountPercentage)
    {
        if (discountPercentage < 0 || discountPercentage > 100)
            throw new ValidationDomainException("Discount percentage must be between 0 and 100.");

        if (Items.Count == 0)
            throw new ValidationDomainException("An order must contain at least one item.");

        foreach (var item in Items)
        {
            item.RecalculateLineTotal();
        }

        DiscountPercentage = Math.Round(discountPercentage, 2, MidpointRounding.AwayFromZero);
        Subtotal = Math.Round(Items.Sum(i => i.LineTotal), 2, MidpointRounding.AwayFromZero);
        DiscountAmount = Math.Round(Subtotal * (DiscountPercentage / 100m), 2, MidpointRounding.AwayFromZero);
        GrandTotal = Math.Max(0m, Math.Round(Subtotal - DiscountAmount, 2, MidpointRounding.AwayFromZero));
        UpdatedAt = DateTime.UtcNow;
    }

    public void Confirm()
    {
        if (Status != OrderStatus.Pending)
            throw new ConflictException($"Only pending orders can be confirmed. Current status: {Status}.");

        Status = OrderStatus.Confirmed;
        ConfirmedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkShipped()
    {
        if (Status != OrderStatus.Confirmed)
            throw new ConflictException($"Only confirmed orders can be marked as shipped. Current status: {Status}.");

        Status = OrderStatus.Shipped;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkDelivered()
    {
        if (Status != OrderStatus.Shipped)
            throw new ConflictException($"Only shipped orders can be marked as delivered. Current status: {Status}.");

        Status = OrderStatus.Delivered;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Cancels a Pending or Confirmed order. Returns true if inventory had been deducted and must be restored.
    /// </summary>
    public bool Cancel()
    {
        if (Status == OrderStatus.Cancelled)
            throw new ConflictException("Order is already cancelled.");

        if (Status == OrderStatus.Shipped || Status == OrderStatus.Delivered)
            throw new ConflictException($"Cannot cancel an order that is already {Status}.");

        var requiresStockRestoration = Status == OrderStatus.Confirmed;
        Status = OrderStatus.Cancelled;
        CancelledAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
        return requiresStockRestoration;
    }
}
