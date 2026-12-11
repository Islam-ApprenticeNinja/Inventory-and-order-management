using Inventory.Domain.Enums;

namespace Inventory.Application.DTOs.Auth;

public record RegisterRequest(
    string FullName,
    string Email,
    string Password);

public record LoginRequest(
    string Email,
    string Password);

public record UserDto(
    int Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAt);

public record AuthResponse(
    string Token,
    DateTime ExpiresAt,
    UserDto User);

public record UpdateUserAccessRequest(
    UserRole Role,
    bool IsActive);
