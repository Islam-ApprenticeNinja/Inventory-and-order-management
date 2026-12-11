namespace Inventory.Application.DTOs.Categories;

public record CategoryDto(
    int Id,
    string Name,
    string? Description,
    int ProductCount,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record CreateCategoryRequest(
    string Name,
    string? Description);

public record UpdateCategoryRequest(
    string Name,
    string? Description);
