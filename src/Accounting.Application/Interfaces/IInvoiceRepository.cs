
using Accounting.Domain.Entities;

namespace Accounting.Application.Interfaces;

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Invoice>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByNumberAsync(
        string invoiceNumber,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Invoice invoice,
        CancellationToken cancellationToken = default);
}
