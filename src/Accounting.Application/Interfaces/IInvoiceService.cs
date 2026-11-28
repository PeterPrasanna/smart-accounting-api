
using Accounting.Application.DTOs.Common;
using Accounting.Application.DTOs.Invoices;
using Accounting.Application.DTOs.Payments;

namespace Accounting.Application.Interfaces;

public interface IInvoiceService
{
    Task<PagedResult<InvoiceSummaryDto>> GetAllAsync(
        InvoiceFilter filter,
        CancellationToken cancellationToken = default);

    Task<InvoiceDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<InvoiceDto> CreateAsync(
        CreateInvoiceRequest request,
        CancellationToken cancellationToken = default);

    Task<InvoiceDto> AddLineAsync(
        Guid id,
        AddInvoiceLineRequest request,
        CancellationToken cancellationToken = default);

    Task<InvoiceDto> RemoveLineAsync(
        Guid id,
        Guid lineId,
        CancellationToken cancellationToken = default);

    Task<InvoiceDto> IssueAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<InvoiceDto> RegisterPaymentAsync(
        Guid id,
        RegisterPaymentRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentDto>> GetPaymentsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<InvoiceDto> CancelAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
