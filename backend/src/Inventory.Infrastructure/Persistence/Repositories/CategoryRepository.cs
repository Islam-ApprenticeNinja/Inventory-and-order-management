using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly InventoryDbContext _dbContext;

    public CategoryRepository(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        var lower = name.ToLower();
        return _dbContext.Categories.AnyAsync(
            c => c.Name.ToLower() == lower && (!excludeId.HasValue || c.Id != excludeId.Value),
            cancellationToken);
    }

    public Task<bool> HasProductsAsync(int categoryId, CancellationToken cancellationToken = default)
        => _dbContext.Products.AnyAsync(p => p.CategoryId == categoryId, cancellationToken);

    public async Task<IReadOnlyList<(Category Category, int ProductCount)>> GetAllWithProductCountAsync(CancellationToken cancellationToken = default)
    {
        var data = await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new { Category = c, ProductCount = c.Products.Count })
            .ToListAsync(cancellationToken);

        return data.Select(x => (x.Category, x.ProductCount)).ToList();
    }

    public async Task AddAsync(Category category, CancellationToken cancellationToken = default)
        => await _dbContext.Categories.AddAsync(category, cancellationToken);

    public void Remove(Category category)
        => _dbContext.Categories.Remove(category);
}
