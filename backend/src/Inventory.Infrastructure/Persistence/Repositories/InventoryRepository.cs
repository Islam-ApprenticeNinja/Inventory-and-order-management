using Inventory.Application.Common;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Repositories;

public class InventoryRepository : IInventoryRepository
{
    private readonly InventoryDbContext _dbContext;

    public InventoryRepository(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<WarehouseStock?> GetWarehouseStockAsync(int productId, int warehouseId, CancellationToken cancellationToken = default)
        => _dbContext.WarehouseStocks
            .Include(ws => ws.Product)
                .ThenInclude(p => p!.Category)
            .Include(ws => ws.Warehouse)
            .FirstOrDefaultAsync(ws => ws.ProductId == productId && ws.WarehouseId == warehouseId, cancellationToken);

    public async Task<IReadOnlyList<WarehouseStock>> GetStocksByProductAsync(int productId, CancellationToken cancellationToken = default)
        => await _dbContext.WarehouseStocks
            .Include(ws => ws.Warehouse)
            .Where(ws => ws.ProductId == productId)
            .ToListAsync(cancellationToken);

    public Task<int> GetTotalProductStockAsync(int productId, CancellationToken cancellationToken = default)
        => _dbContext.WarehouseStocks
            .Where(ws => ws.ProductId == productId)
            .SumAsync(ws => ws.Quantity, cancellationToken);

    public async Task<PagedResult<WarehouseStock>> GetPagedInventoryAsync(
        string? search,
        int? warehouseId,
        int? categoryId,
        bool? lowStockOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.WarehouseStocks
            .AsNoTracking()
            .Include(ws => ws.Product)
                .ThenInclude(p => p!.Category)
            .Include(ws => ws.Warehouse)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(ws =>
                ws.Product!.Name.ToLower().Contains(term) ||
                ws.Product.Sku.ToLower().Contains(term) ||
                ws.Warehouse!.Name.ToLower().Contains(term));
        }

        if (warehouseId.HasValue)
        {
            query = query.Where(ws => ws.WarehouseId == warehouseId.Value);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(ws => ws.Product!.CategoryId == categoryId.Value);
        }

        if (lowStockOnly == true)
        {
            query = query.Where(ws => ws.Product!.CurrentStock <= ws.Product.MinimumStockLevel);
        }

        query = query.OrderBy(ws => ws.Product!.Name).ThenBy(ws => ws.Warehouse!.Name);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<WarehouseStock>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<PagedResult<StockMovement>> GetPagedMovementsAsync(
        int? productId,
        int? warehouseId,
        StockMovementType? movementType,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StockMovements
            .AsNoTracking()
            .Include(sm => sm.Product)
            .Include(sm => sm.Warehouse)
            .Include(sm => sm.RelatedWarehouse)
            .Include(sm => sm.User)
            .AsQueryable();

        if (productId.HasValue)
        {
            query = query.Where(sm => sm.ProductId == productId.Value);
        }

        if (warehouseId.HasValue)
        {
            query = query.Where(sm => sm.WarehouseId == warehouseId.Value);
        }

        if (movementType.HasValue)
        {
            query = query.Where(sm => sm.MovementType == movementType.Value);
        }

        query = query.OrderByDescending(sm => sm.CreatedAt).ThenByDescending(sm => sm.Id);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<StockMovement>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task AddWarehouseStockAsync(WarehouseStock stock, CancellationToken cancellationToken = default)
        => await _dbContext.WarehouseStocks.AddAsync(stock, cancellationToken);

    public async Task AddStockMovementAsync(StockMovement movement, CancellationToken cancellationToken = default)
        => await _dbContext.StockMovements.AddAsync(movement, cancellationToken);
}
