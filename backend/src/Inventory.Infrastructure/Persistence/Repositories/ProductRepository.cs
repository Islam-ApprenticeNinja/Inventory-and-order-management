using Inventory.Application.Common;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly InventoryDbContext _dbContext;

    public ProductRepository(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Product?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        => _dbContext.Products
            .Include(p => p.Category)
            .Include(p => p.WarehouseStocks)
                .ThenInclude(ws => ws.Warehouse)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        return await _dbContext.Products
            .Where(p => idList.Contains(p.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsBySkuAsync(string sku, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        var upper = sku.ToUpper();
        return _dbContext.Products.AnyAsync(
            p => p.Sku.ToUpper() == upper && (!excludeId.HasValue || p.Id != excludeId.Value),
            cancellationToken);
    }

    public Task<bool> HasOrderItemsAsync(int productId, CancellationToken cancellationToken = default)
        => _dbContext.OrderItems.AnyAsync(oi => oi.ProductId == productId, cancellationToken);

    public async Task<bool> HasStockHistoryAsync(int productId, CancellationToken cancellationToken = default)
        => await _dbContext.StockMovements.AnyAsync(sm => sm.ProductId == productId, cancellationToken)
        || await _dbContext.WarehouseStocks.AnyAsync(ws => ws.ProductId == productId && ws.Quantity > 0, cancellationToken);

    public async Task<PagedResult<Product>> GetPagedAsync(
        string? search,
        int? categoryId,
        bool? isActive,
        bool? lowStockOnly,
        string? sortBy,
        bool sortDesc,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Sku.ToLower().Contains(term) ||
                (p.Description != null && p.Description.ToLower().Contains(term)));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(p => p.IsActive == isActive.Value);
        }

        if (lowStockOnly == true)
        {
            query = query.Where(p => p.CurrentStock <= p.MinimumStockLevel);
        }

        query = (sortBy?.ToLowerInvariant(), sortDesc) switch
        {
            ("sku", false) => query.OrderBy(p => p.Sku),
            ("sku", true) => query.OrderByDescending(p => p.Sku),
            ("price" or "sellingprice", false) => query.OrderBy(p => p.SellingPrice),
            ("price" or "sellingprice", true) => query.OrderByDescending(p => p.SellingPrice),
            ("stock" or "currentstock", false) => query.OrderBy(p => p.CurrentStock),
            ("stock" or "currentstock", true) => query.OrderByDescending(p => p.CurrentStock),
            ("createdat", false) => query.OrderBy(p => p.CreatedAt),
            ("createdat", true) => query.OrderByDescending(p => p.CreatedAt),
            ("name", true) => query.OrderByDescending(p => p.Name),
            _ => query.OrderBy(p => p.Name)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Product>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
        => await _dbContext.Products.AddAsync(product, cancellationToken);

    public void Remove(Product product)
        => _dbContext.Products.Remove(product);
}
