using Inventory.Application.Common;
using Inventory.Application.DTOs.Products;
using Inventory.Application.Interfaces;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Application.Services;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetPagedAsync(ProductQueryParams query, CancellationToken cancellationToken = default);
    Task<ProductDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ProductDto> CreateAsync(CreateProductRequest request, int actingUserId, CancellationToken cancellationToken = default);
    Task<ProductDto> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ProductService(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        IWarehouseRepository warehouseRepository,
        IInventoryRepository inventoryRepository,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _warehouseRepository = warehouseRepository;
        _inventoryRepository = inventoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<ProductDto>> GetPagedAsync(ProductQueryParams query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var paged = await _productRepository.GetPagedAsync(
            query.Search,
            query.CategoryId,
            query.IsActive,
            query.LowStockOnly,
            query.SortBy,
            query.SortDesc,
            page,
            pageSize,
            cancellationToken);

        return new PagedResult<ProductDto>
        {
            Items = paged.Items.Select(MapToDto).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<ProductDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        var stocks = product.WarehouseStocks
            .OrderBy(ws => ws.Warehouse?.Name)
            .Select(ws => new ProductWarehouseStockDto(
                ws.WarehouseId,
                ws.Warehouse?.Code ?? string.Empty,
                ws.Warehouse?.Name ?? string.Empty,
                ws.Quantity))
            .ToList();

        return new ProductDetailDto(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.CategoryId,
            product.Category?.Name ?? string.Empty,
            product.PurchasePrice,
            product.SellingPrice,
            product.CurrentStock,
            product.MinimumStockLevel,
            product.IsLowStock,
            product.ImageUrl,
            product.IsActive,
            product.CreatedAt,
            product.UpdatedAt,
            stocks);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, int actingUserId, CancellationToken cancellationToken = default)
    {
        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await _productRepository.ExistsBySkuAsync(sku, null, cancellationToken))
        {
            throw new ConflictException($"A product with SKU '{sku}' already exists.");
        }

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), request.CategoryId);

        Warehouse? initialWarehouse = null;
        if (request.InitialStock > 0)
        {
            initialWarehouse = request.InitialWarehouseId.HasValue
                ? await _warehouseRepository.GetByIdAsync(request.InitialWarehouseId.Value, cancellationToken)
                : await _warehouseRepository.GetDefaultAsync(cancellationToken);

            if (initialWarehouse is null)
            {
                throw new NotFoundException("No target warehouse found for initial stock.");
            }
        }

        var now = DateTime.UtcNow;
        var product = new Product
        {
            Sku = sku,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            CategoryId = category.Id,
            Category = category,
            PurchasePrice = Math.Round(request.PurchasePrice, 2, MidpointRounding.AwayFromZero),
            SellingPrice = Math.Round(request.SellingPrice, 2, MidpointRounding.AwayFromZero),
            CurrentStock = request.InitialStock,
            MinimumStockLevel = request.MinimumStockLevel,
            ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim(),
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _productRepository.AddAsync(product, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            if (request.InitialStock > 0 && initialWarehouse is not null)
            {
                await _inventoryRepository.AddWarehouseStockAsync(new WarehouseStock
                {
                    ProductId = product.Id,
                    WarehouseId = initialWarehouse.Id,
                    Quantity = request.InitialStock,
                    UpdatedAt = now
                }, ct);

                await _inventoryRepository.AddStockMovementAsync(new StockMovement
                {
                    ProductId = product.Id,
                    WarehouseId = initialWarehouse.Id,
                    MovementType = StockMovementType.StockIn,
                    QuantityChange = request.InitialStock,
                    QuantityBefore = 0,
                    QuantityAfter = request.InitialStock,
                    ReferenceType = "InitialProductStock",
                    ReferenceId = product.Id,
                    Reason = "Initial stock on product creation",
                    UserId = actingUserId,
                    CreatedAt = now
                }, ct);

                await _unitOfWork.SaveChangesAsync(ct);
            }
        }, cancellationToken);

        return MapToDto(product);
    }

    public async Task<ProductDto> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await _productRepository.ExistsBySkuAsync(sku, id, cancellationToken))
        {
            throw new ConflictException($"A product with SKU '{sku}' already exists.");
        }

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), request.CategoryId);

        product.Sku = sku;
        product.Name = request.Name.Trim();
        product.Description = request.Description?.Trim();
        product.CategoryId = category.Id;
        product.Category = category;
        product.PurchasePrice = Math.Round(request.PurchasePrice, 2, MidpointRounding.AwayFromZero);
        product.SellingPrice = Math.Round(request.SellingPrice, 2, MidpointRounding.AwayFromZero);
        product.MinimumStockLevel = request.MinimumStockLevel;
        product.ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();
        product.IsActive = request.IsActive;
        product.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(product);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);

        if (await _productRepository.HasOrderItemsAsync(id, cancellationToken) ||
            await _productRepository.HasStockHistoryAsync(id, cancellationToken))
        {
            throw new ConflictException(
                $"Cannot delete product '{product.Name}' because it has existing stock movements or order history. Mark it inactive instead.");
        }

        _productRepository.Remove(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static ProductDto MapToDto(Product p) => new(
        p.Id,
        p.Sku,
        p.Name,
        p.Description,
        p.CategoryId,
        p.Category?.Name ?? string.Empty,
        p.PurchasePrice,
        p.SellingPrice,
        p.CurrentStock,
        p.MinimumStockLevel,
        p.IsLowStock,
        p.ImageUrl,
        p.IsActive,
        p.CreatedAt,
        p.UpdatedAt);
}
