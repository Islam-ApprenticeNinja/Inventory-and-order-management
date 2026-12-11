namespace Inventory.Application.DTOs.Customers;

public record CustomerDto(
    int Id,
    string FullName,
    string Email,
    string? Phone,
    string? CompanyName,
    string? Address,
    string? City,
    string? Country,
    string? Notes,
    bool IsActive,
    int OrderCount,
    decimal TotalSpent,
    DateTime CreatedAt);

public record CreateCustomerRequest(
    string FullName,
    string Email,
    string? Phone,
    string? CompanyName,
    string? Address,
    string? City,
    string? Country,
    string? Notes,
    bool IsActive = true);

public record UpdateCustomerRequest(
    string FullName,
    string Email,
    string? Phone,
    string? CompanyName,
    string? Address,
    string? City,
    string? Country,
    string? Notes,
    bool IsActive);

public record CustomerQueryParams(
    string? Search = null,
    bool? IsActive = null,
    int Page = 1,
    int PageSize = 15);
