using Inventory.Application.Common;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
}

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> HasProductsAsync(int categoryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(Category Category, int ProductCount)>> GetAllWithProductCountAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Category category, CancellationToken cancellationToken = default);
    void Remove(Category category);
}

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Product?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);
    Task<bool> ExistsBySkuAsync(string sku, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> HasOrderItemsAsync(int productId, CancellationToken cancellationToken = default);
    Task<bool> HasStockHistoryAsync(int productId, CancellationToken cancellationToken = default);
    Task<PagedResult<Product>> GetPagedAsync(
        string? search,
        int? categoryId,
        bool? isActive,
        bool? lowStockOnly,
        string? sortBy,
        bool sortDesc,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task AddAsync(Product product, CancellationToken cancellationToken = default);
    void Remove(Product product);
}

public interface IWarehouseRepository
{
    Task<Warehouse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Warehouse?> GetDefaultAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Warehouse>> GetAllAsync(bool? isActive = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeOrNameAsync(string code, string name, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> HasStocksOrOrderItemsAsync(int warehouseId, CancellationToken cancellationToken = default);
    Task AddAsync(Warehouse warehouse, CancellationToken cancellationToken = default);
    void Remove(Warehouse warehouse);
}

public interface IInventoryRepository
{
    Task<WarehouseStock?> GetWarehouseStockAsync(int productId, int warehouseId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WarehouseStock>> GetStocksByProductAsync(int productId, CancellationToken cancellationToken = default);
    Task<int> GetTotalProductStockAsync(int productId, CancellationToken cancellationToken = default);
    Task<PagedResult<WarehouseStock>> GetPagedInventoryAsync(
        string? search,
        int? warehouseId,
        int? categoryId,
        bool? lowStockOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<PagedResult<StockMovement>> GetPagedMovementsAsync(
        int? productId,
        int? warehouseId,
        StockMovementType? movementType,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task AddWarehouseStockAsync(WarehouseStock stock, CancellationToken cancellationToken = default);
    Task AddStockMovementAsync(StockMovement movement, CancellationToken cancellationToken = default);
}

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> HasOrdersAsync(int customerId, CancellationToken cancellationToken = default);
    Task<PagedResult<Customer>> GetPagedAsync(
        string? search,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task AddAsync(Customer customer, CancellationToken cancellationToken = default);
    void Remove(Customer customer);
}

public interface IOrderRepository
{
    Task<Order?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResult<Order>> GetPagedAsync(
        string? search,
        OrderStatus? status,
        int? customerId,
        DateTime? fromDate,
        DateTime? toDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> GetByCustomerIdAsync(int customerId, CancellationToken cancellationToken = default);
    Task<string> GenerateNextOrderNumberAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
}
