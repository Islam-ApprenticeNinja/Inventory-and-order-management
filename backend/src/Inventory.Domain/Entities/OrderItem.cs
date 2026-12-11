using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }

    public void RecalculateLineTotal()
    {
        if (Quantity <= 0)
            throw new ValidationDomainException("Order item quantity must be greater than zero.");
        if (UnitPrice < 0)
            throw new ValidationDomainException("Order item unit price cannot be negative.");

        LineTotal = Math.Round(UnitPrice * Quantity, 2, MidpointRounding.AwayFromZero);
    }
}
