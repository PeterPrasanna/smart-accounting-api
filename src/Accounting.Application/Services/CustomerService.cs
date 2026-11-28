
using Accounting.Application.DTOs.Common;
using Accounting.Application.DTOs.Customers;
using Accounting.Application.Exceptions;
using Accounting.Application.Interfaces;
using Accounting.Domain.Entities;

namespace Accounting.Application.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public CustomerService(
        ICustomerRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<CustomerDto>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || page > 1_000_000)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (pageSize < 1 || pageSize > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }

        var (items, totalCount) =
            await _repository.GetPagedAsync(
                page,
                pageSize,
                search,
                cancellationToken);

        return new PagedResult<CustomerDto>(
            items.Select(MapToDto).ToList(),
            page,
            pageSize,
            totalCount);
    }

    public async Task<CustomerDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var customer = await GetCustomerAsync(
            id, cancellationToken);

        return MapToDto(customer);
    }

    public async Task<CustomerDto> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var customer = new Customer(
            request.Name,
            request.Email,
            request.Siret);

        await _repository.AddAsync(
            customer, cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToDto(customer);
    }

    public async Task<CustomerDto> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var customer = await GetCustomerAsync(
            id, cancellationToken);

        customer.Update(
            request.Name,
            request.Email,
            request.Siret);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToDto(customer);
    }

    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var customer = await GetCustomerAsync(
            id, cancellationToken);

        if (await _repository.HasInvoicesAsync(
            id, cancellationToken))
        {
            throw new ConflictException(
                "A customer with invoices cannot be deleted.");
        }

        _repository.Remove(customer);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
    }

    private async Task<Customer> GetCustomerAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await _repository.GetByIdAsync(
            id, cancellationToken)
            ?? throw new NotFoundException("Customer", id);
    }

    private static CustomerDto MapToDto(Customer customer)
    {
        return new CustomerDto(
            customer.Id,
            customer.Name,
            customer.Email,
            customer.Siret,
            customer.CreatedAt);
    }
}
