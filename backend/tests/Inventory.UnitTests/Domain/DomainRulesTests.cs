using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.UnitTests.Domain;

public class DomainRulesTests
{
    [Fact]
    public void Product_AdjustTotalStock_ShouldRejectNegativeInventory()
    {
        var product = new Product { Name = "Laptop", Sku = "LAP-1", CurrentStock = 5, MinimumStockLevel = 3 };

        Assert.Throws<InsufficientStockException>(() => product.AdjustTotalStock(-6));
        Assert.Equal(5, product.CurrentStock);
    }

    [Fact]
    public void Product_IsLowStock_ShouldReturnTrueAtOrBelowMinimum()
    {
        var product = new Product { CurrentStock = 5, MinimumStockLevel = 5 };
        Assert.True(product.IsLowStock);

        product.AdjustTotalStock(1);
        Assert.False(product.IsLowStock);
    }

    [Fact]
    public void WarehouseStock_Decrease_ShouldRejectInsufficientStock()
    {
        var stock = new WarehouseStock { ProductId = 1, WarehouseId = 1, Quantity = 4 };

        Assert.Throws<InsufficientStockException>(() => stock.Decrease(5));
        Assert.Equal(4, stock.Quantity);
    }

    [Fact]
    public void Order_RecalculateTotals_ShouldComputeSubtotalDiscountAndGrandTotal()
    {
        var order = new Order
        {
            Items = new List<OrderItem>
            {
                new() { ProductId = 1, WarehouseId = 1, Quantity = 2, UnitPrice = 150.00m },
                new() { ProductId = 2, WarehouseId = 1, Quantity = 3, UnitPrice = 50.00m }
            }
        };

        order.RecalculateTotals(10m);

        Assert.Equal(450.00m, order.Subtotal);
        Assert.Equal(45.00m, order.DiscountAmount);
        Assert.Equal(405.00m, order.GrandTotal);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Order_RecalculateTotals_ShouldRejectInvalidDiscount(decimal discount)
    {
        var order = new Order
        {
            Items = new List<OrderItem>
            {
                new() { ProductId = 1, WarehouseId = 1, Quantity = 1, UnitPrice = 100m }
            }
        };

        Assert.Throws<ValidationDomainException>(() => order.RecalculateTotals(discount));
    }

    [Fact]
    public void Order_StatusTransitions_ShouldEnforceValidLifecycle()
    {
        var order = new Order { Status = OrderStatus.Pending };

        Assert.Throws<ConflictException>(() => order.MarkShipped());
        Assert.Throws<ConflictException>(() => order.MarkDelivered());

        order.Confirm();
        Assert.Equal(OrderStatus.Confirmed, order.Status);

        order.MarkShipped();
        Assert.Equal(OrderStatus.Shipped, order.Status);

        order.MarkDelivered();
        Assert.Equal(OrderStatus.Delivered, order.Status);

        Assert.Throws<ConflictException>(() => order.Cancel());
    }

    [Fact]
    public void Order_Cancel_ShouldReturnTrueOnlyWhenConfirmed()
    {
        var pendingOrder = new Order { Status = OrderStatus.Pending };
        Assert.False(pendingOrder.Cancel());
        Assert.Equal(OrderStatus.Cancelled, pendingOrder.Status);

        var confirmedOrder = new Order { Status = OrderStatus.Confirmed };
        Assert.True(confirmedOrder.Cancel());
        Assert.Equal(OrderStatus.Cancelled, confirmedOrder.Status);
    }
}
