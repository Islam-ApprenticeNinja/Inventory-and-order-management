using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Repositories;

public class WarehouseRepository : IWarehouseRepository
{
    private readonly InventoryDbContext _dbContext;

    public WarehouseRepository(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Warehouse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _dbContext.Warehouses
            .Include(w => w.WarehouseStocks)
            .FirstOrDefaultAsync(w => w.Id == id, cancellationToken);

    public Task<Warehouse?> GetDefaultAsync(CancellationToken cancellationToken = default)
        => _dbContext.Warehouses
            .OrderByDescending(w => w.IsDefault)
            .ThenBy(w => w.Id)
            .FirstOrDefaultAsync(w => w.IsActive, cancellationToken);

    public async Task<IReadOnlyList<Warehouse>> GetAllAsync(bool? isActive = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Warehouses
            .AsNoTracking()
            .Include(w => w.WarehouseStocks)
            .AsQueryable();

        if (isActive.HasValue)
        {
            query = query.Where(w => w.IsActive == isActive.Value);
        }

        return await query
            .OrderByDescending(w => w.IsDefault)
            .ThenBy(w => w.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsByCodeOrNameAsync(string code, string name, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        var upperCode = code.ToUpper();
        var lowerName = name.ToLower();
        return _dbContext.Warehouses.AnyAsync(
            w => (w.Code.ToUpper() == upperCode || w.Name.ToLower() == lowerName)
                 && (!excludeId.HasValue || w.Id != excludeId.Value),
            cancellationToken);
    }

    public async Task<bool> HasStocksOrOrderItemsAsync(int warehouseId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.WarehouseStocks.AnyAsync(ws => ws.WarehouseId == warehouseId && ws.Quantity > 0, cancellationToken)
            || await _dbContext.OrderItems.AnyAsync(oi => oi.WarehouseId == warehouseId, cancellationToken)
            || await _dbContext.StockMovements.AnyAsync(sm => sm.WarehouseId == warehouseId, cancellationToken);
    }

    public async Task AddAsync(Warehouse warehouse, CancellationToken cancellationToken = default)
        => await _dbContext.Warehouses.AddAsync(warehouse, cancellationToken);

    public void Remove(Warehouse warehouse)
        => _dbContext.Warehouses.Remove(warehouse);
}
