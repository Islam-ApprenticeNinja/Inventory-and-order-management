namespace Inventory.Application.DTOs.Products;

public record ProductWarehouseStockDto(
    int WarehouseId,
    string WarehouseCode,
    string WarehouseName,
    int Quantity);

public record ProductDto(
    int Id,
    string Sku,
    string Name,
    string? Description,
    int CategoryId,
    string CategoryName,
    decimal PurchasePrice,
    decimal SellingPrice,
    int CurrentStock,
    int MinimumStockLevel,
    bool IsLowStock,
    string? ImageUrl,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record ProductDetailDto(
    int Id,
    string Sku,
    string Name,
    string? Description,
    int CategoryId,
    string CategoryName,
    decimal PurchasePrice,
    decimal SellingPrice,
    int CurrentStock,
    int MinimumStockLevel,
    bool IsLowStock,
    string? ImageUrl,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<ProductWarehouseStockDto> WarehouseStocks);

public record CreateProductRequest(
    string Sku,
    string Name,
    string? Description,
    int CategoryId,
    decimal PurchasePrice,
    decimal SellingPrice,
    int MinimumStockLevel,
    string? ImageUrl,
    bool IsActive = true,
    int InitialStock = 0,
    int? InitialWarehouseId = null);

public record UpdateProductRequest(
    string Sku,
    string Name,
    string? Description,
    int CategoryId,
    decimal PurchasePrice,
    decimal SellingPrice,
    int MinimumStockLevel,
    string? ImageUrl,
    bool IsActive);

public record ProductQueryParams(
    string? Search = null,
    int? CategoryId = null,
    bool? IsActive = null,
    bool? LowStockOnly = null,
    string? SortBy = null,
    bool SortDesc = false,
    int Page = 1,
    int PageSize = 10);
