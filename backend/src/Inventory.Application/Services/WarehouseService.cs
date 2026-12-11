using Inventory.Application.DTOs.Warehouses;
using Inventory.Application.Interfaces;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;

namespace Inventory.Application.Services;

public interface IWarehouseService
{
    Task<IReadOnlyList<WarehouseDto>> GetAllAsync(bool? isActive = null, CancellationToken cancellationToken = default);
    Task<WarehouseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<WarehouseDto> CreateAsync(CreateWarehouseRequest request, CancellationToken cancellationToken = default);
    Task<WarehouseDto> UpdateAsync(int id, UpdateWarehouseRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class WarehouseService : IWarehouseService
{
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IUnitOfWork _unitOfWork;

    public WarehouseService(IWarehouseRepository warehouseRepository, IUnitOfWork unitOfWork)
    {
        _warehouseRepository = warehouseRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<WarehouseDto>> GetAllAsync(bool? isActive = null, CancellationToken cancellationToken = default)
    {
        var warehouses = await _warehouseRepository.GetAllAsync(isActive, cancellationToken);
        return warehouses.Select(MapToDto).ToList();
    }

    public async Task<WarehouseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var warehouse = await _warehouseRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Warehouse), id);
        return MapToDto(warehouse);
    }

    public async Task<WarehouseDto> CreateAsync(CreateWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();

        if (await _warehouseRepository.ExistsByCodeOrNameAsync(code, name, null, cancellationToken))
        {
            throw new ConflictException($"A warehouse with code '{code}' or name '{name}' already exists.");
        }

        var now = DateTime.UtcNow;
        var warehouse = new Warehouse
        {
            Code = code,
            Name = name,
            Address = request.Address?.Trim(),
            City = request.City?.Trim(),
            Country = request.Country?.Trim(),
            Phone = request.Phone?.Trim(),
            IsDefault = request.IsDefault,
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (warehouse.IsDefault)
            {
                var currentDefault = await _warehouseRepository.GetDefaultAsync(ct);
                if (currentDefault is not null)
                {
                    currentDefault.IsDefault = false;
                }
            }

            await _warehouseRepository.AddAsync(warehouse, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        return MapToDto(warehouse);
    }

    public async Task<WarehouseDto> UpdateAsync(int id, UpdateWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        var warehouse = await _warehouseRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Warehouse), id);

        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();

        if (await _warehouseRepository.ExistsByCodeOrNameAsync(code, name, id, cancellationToken))
        {
            throw new ConflictException($"A warehouse with code '{code}' or name '{name}' already exists.");
        }

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (request.IsDefault && !warehouse.IsDefault)
            {
                var currentDefault = await _warehouseRepository.GetDefaultAsync(ct);
                if (currentDefault is not null && currentDefault.Id != id)
                {
                    currentDefault.IsDefault = false;
                }
            }

            warehouse.Code = code;
            warehouse.Name = name;
            warehouse.Address = request.Address?.Trim();
            warehouse.City = request.City?.Trim();
            warehouse.Country = request.Country?.Trim();
            warehouse.Phone = request.Phone?.Trim();
            warehouse.IsDefault = request.IsDefault;
            warehouse.IsActive = request.IsActive;
            warehouse.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        return MapToDto(warehouse);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var warehouse = await _warehouseRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Warehouse), id);

        if (await _warehouseRepository.HasStocksOrOrderItemsAsync(id, cancellationToken))
        {
            throw new ConflictException($"Cannot delete warehouse '{warehouse.Name}' because it has associated stock records or order items.");
        }

        _warehouseRepository.Remove(warehouse);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static WarehouseDto MapToDto(Warehouse w)
    {
        var productCount = w.WarehouseStocks.Count(ws => ws.Quantity > 0);
        var totalUnits = w.WarehouseStocks.Sum(ws => ws.Quantity);
        return new WarehouseDto(
            w.Id,
            w.Code,
            w.Name,
            w.Address,
            w.City,
            w.Country,
            w.Phone,
            w.IsDefault,
            w.IsActive,
            productCount,
            totalUnits,
            w.CreatedAt);
    }
}
