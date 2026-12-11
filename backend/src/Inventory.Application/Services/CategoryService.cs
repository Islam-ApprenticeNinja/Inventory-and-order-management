using Inventory.Application.DTOs.Categories;
using Inventory.Application.Interfaces;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;

namespace Inventory.Application.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CategoryDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<CategoryDto> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CategoryService(ICategoryRepository categoryRepository, IUnitOfWork unitOfWork)
    {
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _categoryRepository.GetAllWithProductCountAsync(cancellationToken);
        return items.Select(x => MapToDto(x.Category, x.ProductCount)).ToList();
    }

    public async Task<CategoryDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var all = await _categoryRepository.GetAllWithProductCountAsync(cancellationToken);
        var match = all.FirstOrDefault(x => x.Category.Id == id);
        if (match.Category is null)
        {
            throw new NotFoundException(nameof(Category), id);
        }
        return MapToDto(match.Category, match.ProductCount);
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        if (await _categoryRepository.ExistsByNameAsync(name, null, cancellationToken))
        {
            throw new ConflictException($"A category named '{name}' already exists.");
        }

        var now = DateTime.UtcNow;
        var category = new Category
        {
            Name = name,
            Description = request.Description?.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        await _categoryRepository.AddAsync(category, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(category, 0);
    }

    public async Task<CategoryDto> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), id);

        var name = request.Name.Trim();
        if (await _categoryRepository.ExistsByNameAsync(name, id, cancellationToken))
        {
            throw new ConflictException($"A category named '{name}' already exists.");
        }

        category.Name = name;
        category.Description = request.Description?.Trim();
        category.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var all = await _categoryRepository.GetAllWithProductCountAsync(cancellationToken);
        var count = all.FirstOrDefault(x => x.Category.Id == id).ProductCount;
        return MapToDto(category, count);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), id);

        if (await _categoryRepository.HasProductsAsync(id, cancellationToken))
        {
            throw new ConflictException($"Cannot delete category '{category.Name}' because products are associated with it.");
        }

        _categoryRepository.Remove(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static CategoryDto MapToDto(Category c, int productCount)
        => new(c.Id, c.Name, c.Description, productCount, c.CreatedAt, c.UpdatedAt);
}
