namespace Inventory.Application.DTOs.Warehouses;

public record WarehouseDto(
    int Id,
    string Code,
    string Name,
    string? Address,
    string? City,
    string? Country,
    string? Phone,
    bool IsDefault,
    bool IsActive,
    int ProductCount,
    int TotalUnits,
    DateTime CreatedAt);

public record CreateWarehouseRequest(
    string Code,
    string Name,
    string? Address,
    string? City,
    string? Country,
    string? Phone,
    bool IsDefault = false,
    bool IsActive = true);

public record UpdateWarehouseRequest(
    string Code,
    string Name,
    string? Address,
    string? City,
    string? Country,
    string? Phone,
    bool IsDefault,
    bool IsActive);
