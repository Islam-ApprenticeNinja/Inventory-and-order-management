using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

public class Product
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public int CurrentStock { get; set; }
    public int MinimumStockLevel { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WarehouseStock> WarehouseStocks { get; set; } = new List<WarehouseStock>();
    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public bool IsLowStock => CurrentStock <= MinimumStockLevel;

    public void SetTotalStock(int newTotalStock)
    {
        if (newTotalStock < 0)
            throw new InsufficientStockException($"Product '{Name}' (SKU: {Sku}) cannot have negative total stock.");

        CurrentStock = newTotalStock;
        UpdatedAt = DateTime.UtcNow;
        ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }

    public void AdjustTotalStock(int delta)
    {
        var updated = CurrentStock + delta;
        if (updated < 0)
            throw new InsufficientStockException(
                $"Insufficient total stock for '{Name}' (SKU: {Sku}). Available: {CurrentStock}, requested change: {delta}.");

        CurrentStock = updated;
        UpdatedAt = DateTime.UtcNow;
        ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }
}
