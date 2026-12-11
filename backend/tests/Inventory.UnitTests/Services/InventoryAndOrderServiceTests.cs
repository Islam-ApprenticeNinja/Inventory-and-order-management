using Inventory.Application.DTOs.Inventory;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.Interfaces;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Application.Services;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;
using Moq;

namespace Inventory.UnitTests.Services;

public class InventoryAndOrderServiceTests
{
    private static Mock<IUnitOfWork> CreatePassThroughUnitOfWork()
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        uow.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((fn, ct) => fn(ct));
        uow.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<WarehouseStockItemDto>>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task<WarehouseStockItemDto>>, CancellationToken>((fn, ct) => fn(ct));
        uow.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<OrderDetailDto>>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task<OrderDetailDto>>, CancellationToken>((fn, ct) => fn(ct));
        return uow;
    }

    [Fact]
    public async Task InventoryService_StockOut_ShouldThrowWhenInsufficientWarehouseStock()
    {
        var invRepo = new Mock<IInventoryRepository>();
        var prodRepo = new Mock<IProductRepository>();
        var whRepo = new Mock<IWarehouseRepository>();
        var uow = CreatePassThroughUnitOfWork();

        var product = new Product { Id = 1, Name = "Monitor", Sku = "MON-1", CurrentStock = 3 };
        var warehouse = new Warehouse { Id = 1, Name = "Main", Code = "WH-1", IsActive = true };
        var stock = new WarehouseStock { Id = 1, ProductId = 1, WarehouseId = 1, Quantity = 3, Product = product, Warehouse = warehouse };

        prodRepo.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(product);
        whRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(warehouse);
        invRepo.Setup(r => r.GetWarehouseStockAsync(1, 1, It.IsAny<CancellationToken>())).ReturnsAsync(stock);

        var service = new InventoryService(invRepo.Object, prodRepo.Object, whRepo.Object, uow.Object);

        await Assert.ThrowsAsync<InsufficientStockException>(() =>
            service.StockOutAsync(new StockOutRequest(1, 1, 5, "Test"), userId: 1));
    }

    [Fact]
    public async Task InventoryService_Transfer_ShouldMoveStockAndRecordTwoMovements()
    {
        var invRepo = new Mock<IInventoryRepository>();
        var prodRepo = new Mock<IProductRepository>();
        var whRepo = new Mock<IWarehouseRepository>();
        var uow = CreatePassThroughUnitOfWork();

        var product = new Product { Id = 1, Name = "Mouse", Sku = "MSE-1", CurrentStock = 10 };
        var srcWh = new Warehouse { Id = 1, Name = "Main", Code = "WH-1", IsActive = true };
        var dstWh = new Warehouse { Id = 2, Name = "East", Code = "WH-2", IsActive = true };
        var srcStock = new WarehouseStock { Id = 1, ProductId = 1, WarehouseId = 1, Quantity = 10 };
        var dstStock = new WarehouseStock { Id = 2, ProductId = 1, WarehouseId = 2, Quantity = 2 };

        prodRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(product);
        whRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(srcWh);
        whRepo.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(dstWh);
        invRepo.Setup(r => r.GetWarehouseStockAsync(1, 1, It.IsAny<CancellationToken>())).ReturnsAsync(srcStock);
        invRepo.Setup(r => r.GetWarehouseStockAsync(1, 2, It.IsAny<CancellationToken>())).ReturnsAsync(dstStock);

        var movements = new List<StockMovement>();
        invRepo.Setup(r => r.AddStockMovementAsync(It.IsAny<StockMovement>(), It.IsAny<CancellationToken>()))
            .Callback<StockMovement, CancellationToken>((m, _) => movements.Add(m))
            .Returns(Task.CompletedTask);

        var service = new InventoryService(invRepo.Object, prodRepo.Object, whRepo.Object, uow.Object);
        await service.TransferStockAsync(new StockTransferRequest(1, 1, 2, 4, "Rebalance"), userId: 1);

        Assert.Equal(6, srcStock.Quantity);
        Assert.Equal(6, dstStock.Quantity);
        Assert.Equal(2, movements.Count);
        Assert.Contains(movements, m => m.MovementType == StockMovementType.TransferOut && m.QuantityChange == -4);
        Assert.Contains(movements, m => m.MovementType == StockMovementType.TransferIn && m.QuantityChange == 4);
    }

    [Fact]
    public async Task OrderService_ConfirmAndCancel_ShouldDeductAndRestoreStock()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var custRepo = new Mock<ICustomerRepository>();
        var prodRepo = new Mock<IProductRepository>();
        var whRepo = new Mock<IWarehouseRepository>();
        var invRepo = new Mock<IInventoryRepository>();
        var uow = CreatePassThroughUnitOfWork();

        var product = new Product { Id = 1, Name = "Desk", Sku = "DSK-1", SellingPrice = 500m, CurrentStock = 10, IsActive = true };
        var warehouse = new Warehouse { Id = 1, Name = "Main", Code = "WH-1", IsActive = true };
        var stock = new WarehouseStock { Id = 1, ProductId = 1, WarehouseId = 1, Quantity = 10, Product = product, Warehouse = warehouse };

        var order = new Order
        {
            Id = 99,
            OrderNumber = "ORD-2026-0099",
            CustomerId = 1,
            Status = OrderStatus.Pending,
            Items = new List<OrderItem>
            {
                new() { Id = 1, ProductId = 1, Product = product, WarehouseId = 1, Warehouse = warehouse, Quantity = 3, UnitPrice = 500m, LineTotal = 1500m }
            }
        };

        orderRepo.Setup(r => r.GetByIdWithDetailsAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        invRepo.Setup(r => r.GetWarehouseStockAsync(1, 1, It.IsAny<CancellationToken>())).ReturnsAsync(stock);

        var service = new OrderService(orderRepo.Object, custRepo.Object, prodRepo.Object, whRepo.Object, invRepo.Object, uow.Object);

        var confirmed = await service.ConfirmAsync(99, userId: 1);
        Assert.Equal("Confirmed", confirmed.Status);
        Assert.Equal(7, stock.Quantity);
        Assert.Equal(7, product.CurrentStock);

        var cancelled = await service.CancelAsync(99, userId: 1);
        Assert.Equal("Cancelled", cancelled.Status);
        Assert.Equal(10, stock.Quantity);
        Assert.Equal(10, product.CurrentStock);
    }
}
