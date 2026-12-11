using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

public class WarehouseStock
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public int Quantity { get; set; }
    public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public void Increase(int amount)
    {
        if (amount <= 0)
            throw new ValidationDomainException("Stock increase amount must be greater than zero.");

        Quantity += amount;
        UpdatedAt = DateTime.UtcNow;
        ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }

    public void Decrease(int amount)
    {
        if (amount <= 0)
            throw new ValidationDomainException("Stock decrease amount must be greater than zero.");

        if (Quantity < amount)
            throw new InsufficientStockException(
                $"Insufficient warehouse stock for product ID {ProductId} in warehouse ID {WarehouseId}. Available: {Quantity}, requested: {amount}.");

        Quantity -= amount;
        UpdatedAt = DateTime.UtcNow;
        ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }

    public int SetQuantity(int newQuantity)
    {
        if (newQuantity < 0)
            throw new InsufficientStockException("Warehouse stock quantity cannot be negative.");

        var delta = newQuantity - Quantity;
        Quantity = newQuantity;
        UpdatedAt = DateTime.UtcNow;
        ConcurrencyStamp = Guid.NewGuid().ToString("N");
        return delta;
    }
}
