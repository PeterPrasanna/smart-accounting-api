
using Accounting.Domain.Entities;

namespace Accounting.Application.Interfaces;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Customer>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Customer> Items, int TotalCount)>
        GetPagedAsync(
            int page,
            int pageSize,
            string? search = null,
            CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> HasInvoicesAsync(
        Guid customerId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Customer customer,
        CancellationToken cancellationToken = default);

    void Remove(Customer customer);
}
