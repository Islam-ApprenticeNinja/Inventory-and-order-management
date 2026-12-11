using Inventory.Application.Common;
using Inventory.Application.DTOs.Customers;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.Interfaces;
using Inventory.Application.Interfaces.Repositories;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Application.Services;

public interface ICustomerService
{
    Task<PagedResult<CustomerDto>> GetPagedAsync(CustomerQueryParams query, CancellationToken cancellationToken = default);
    Task<CustomerDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderSummaryDto>> GetOrderHistoryAsync(int customerId, CancellationToken cancellationToken = default);
    Task<CustomerDto> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<CustomerDto> UpdateAsync(int id, UpdateCustomerRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CustomerService(
        ICustomerRepository customerRepository,
        IOrderRepository orderRepository,
        IUnitOfWork unitOfWork)
    {
        _customerRepository = customerRepository;
        _orderRepository = orderRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<CustomerDto>> GetPagedAsync(CustomerQueryParams query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var paged = await _customerRepository.GetPagedAsync(query.Search, query.IsActive, page, pageSize, cancellationToken);
        return new PagedResult<CustomerDto>
        {
            Items = paged.Items.Select(MapToDto).ToList(),
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<CustomerDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await _customerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Customer), id);
        return MapToDto(customer);
    }

    public async Task<IReadOnlyList<OrderSummaryDto>> GetOrderHistoryAsync(int customerId, CancellationToken cancellationToken = default)
    {
        _ = await _customerRepository.GetByIdAsync(customerId, cancellationToken)
            ?? throw new NotFoundException(nameof(Customer), customerId);

        var orders = await _orderRepository.GetByCustomerIdAsync(customerId, cancellationToken);
        return orders.Select(OrderService.MapSummary).ToList();
    }

    public async Task<CustomerDto> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _customerRepository.ExistsByEmailAsync(email, null, cancellationToken))
        {
            throw new ConflictException($"A customer with email '{email}' already exists.");
        }

        var now = DateTime.UtcNow;
        var customer = new Customer
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = request.Phone?.Trim(),
            CompanyName = request.CompanyName?.Trim(),
            Address = request.Address?.Trim(),
            City = request.City?.Trim(),
            Country = request.Country?.Trim(),
            Notes = request.Notes?.Trim(),
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _customerRepository.AddAsync(customer, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(customer);
    }

    public async Task<CustomerDto> UpdateAsync(int id, UpdateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var customer = await _customerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Customer), id);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _customerRepository.ExistsByEmailAsync(email, id, cancellationToken))
        {
            throw new ConflictException($"A customer with email '{email}' already exists.");
        }

        customer.FullName = request.FullName.Trim();
        customer.Email = email;
        customer.Phone = request.Phone?.Trim();
        customer.CompanyName = request.CompanyName?.Trim();
        customer.Address = request.Address?.Trim();
        customer.City = request.City?.Trim();
        customer.Country = request.Country?.Trim();
        customer.Notes = request.Notes?.Trim();
        customer.IsActive = request.IsActive;
        customer.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(customer);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await _customerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Customer), id);

        if (await _customerRepository.HasOrdersAsync(id, cancellationToken))
        {
            throw new ConflictException($"Cannot delete customer '{customer.FullName}' because they have existing orders.");
        }

        _customerRepository.Remove(customer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static CustomerDto MapToDto(Customer c)
    {
        var nonCancelled = c.Orders.Where(o => o.Status != OrderStatus.Cancelled).ToList();
        return new CustomerDto(
            c.Id,
            c.FullName,
            c.Email,
            c.Phone,
            c.CompanyName,
            c.Address,
            c.City,
            c.Country,
            c.Notes,
            c.IsActive,
            c.Orders.Count,
            nonCancelled.Sum(o => o.GrandTotal),
            c.CreatedAt);
    }
}
