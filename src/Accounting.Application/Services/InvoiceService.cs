
using Accounting.Application.DTOs.Common;
using Accounting.Application.DTOs.Invoices;
using Accounting.Application.DTOs.Payments;
using Accounting.Application.Exceptions;
using Accounting.Application.Interfaces;
using Accounting.Domain.Entities;
using Accounting.Domain.Exceptions;

namespace Accounting.Application.Services;

public class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IUnitOfWork _unitOfWork;

    public InvoiceService(
        IInvoiceRepository invoiceRepository,
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork)
    {
        _invoiceRepository = invoiceRepository;
        _customerRepository = customerRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<InvoiceSummaryDto>> GetAllAsync(
        InvoiceFilter filter,
        CancellationToken cancellationToken = default)
    {
        if (filter.Page < 1 || filter.Page > 1_000_000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(filter.Page));
        }

        if (filter.PageSize < 1 || filter.PageSize > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(filter.PageSize));
        }

        if (filter.DueDateFrom.HasValue &&
            filter.DueDateTo.HasValue &&
            filter.DueDateFrom.Value.Date >
            filter.DueDateTo.Value.Date)
        {
            throw new DomainException(
                "The start date must precede or equal the end date.");
        }

        var (items, totalCount) =
            await _invoiceRepository.GetPagedAsync(
                filter, cancellationToken);

        return new PagedResult<InvoiceSummaryDto>(
            items.Select(MapToSummaryDto).ToList(),
            filter.Page,
            filter.PageSize,
            totalCount);
    }

    public async Task<InvoiceDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var invoice = await GetInvoiceAsync(
            id, cancellationToken);

        return MapToDto(invoice);
    }

    public async Task<InvoiceDto> CreateAsync(
        CreateInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        var invoice = new Invoice(
            request.CustomerId,
            request.InvoiceNumber,
            request.DueDate);

        if (!await _customerRepository.ExistsAsync(
            request.CustomerId, cancellationToken))
        {
            throw new NotFoundException(
                "Customer", request.CustomerId);
        }

        if (await _invoiceRepository.ExistsByNumberAsync(
            invoice.InvoiceNumber, cancellationToken))
        {
            throw new ConflictException(
                "An invoice with this number already exists.");
        }

        await _invoiceRepository.AddAsync(
            invoice, cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToDto(invoice);
    }

    public async Task<InvoiceDto> AddLineAsync(
        Guid id,
        AddInvoiceLineRequest request,
        CancellationToken cancellationToken = default)
    {
        var invoice = await GetInvoiceAsync(
            id, cancellationToken);

        if (decimal.Round(request.UnitPrice, 4) != request.UnitPrice)
        {
            throw new DomainException(
                "Unit price cannot exceed four decimal places.");
        }

        if (decimal.Round(request.VatRate, 2) != request.VatRate)
        {
            throw new DomainException(
                "VAT rate cannot exceed two decimal places.");
        }

        invoice.AddLine(
            request.Description,
            request.Quantity,
            request.UnitPrice,
            request.VatRate);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToDto(invoice);
    }

    public async Task<InvoiceDto> RemoveLineAsync(
        Guid id,
        Guid lineId,
        CancellationToken cancellationToken = default)
    {
        var invoice = await GetInvoiceAsync(
            id, cancellationToken);

        if (!invoice.Lines.Any(x => x.Id == lineId))
        {
            throw new NotFoundException(
                "Invoice line", lineId);
        }

        invoice.RemoveLine(lineId);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToDto(invoice);
    }

    public async Task<InvoiceDto> IssueAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var invoice = await GetInvoiceAsync(
            id, cancellationToken);

        invoice.Issue();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToDto(invoice);
    }

    public async Task<InvoiceDto> RegisterPaymentAsync(
        Guid id,
        RegisterPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var invoice = await GetInvoiceAsync(
            id, cancellationToken);

        invoice.RegisterPayment(
            request.Amount,
            request.Method);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToDto(invoice);
    }

    public async Task<IReadOnlyList<PaymentDto>> GetPaymentsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var invoice = await GetInvoiceAsync(
            id, cancellationToken);

        return invoice.Payments
            .OrderByDescending(x => x.PaymentDate)
            .Select(MapPaymentToDto)
            .ToList();
    }

    public async Task<InvoiceDto> CancelAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var invoice = await GetInvoiceAsync(
            id, cancellationToken);

        invoice.Cancel();

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return MapToDto(invoice);
    }

    private async Task<Invoice> GetInvoiceAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return await _invoiceRepository.GetByIdAsync(
            id, cancellationToken)
            ?? throw new NotFoundException("Invoice", id);
    }

    private static InvoiceLineDto MapLineToDto(
        InvoiceLine line)
    {
        return new InvoiceLineDto(
            line.Id,
            line.Description,
            line.Quantity,
            line.UnitPrice,
            line.VatRate,
            line.TotalExcludingTax,
            line.VatAmount,
            line.TotalIncludingTax);
    }

    private static PaymentDto MapPaymentToDto(
        Payment payment)
    {
        return new PaymentDto(
            payment.Id,
            payment.InvoiceId,
            payment.Amount,
            payment.Method,
            payment.PaymentDate);
    }

    private static InvoiceSummaryDto MapToSummaryDto(
        Invoice invoice)
    {
        return new InvoiceSummaryDto(
            invoice.Id,
            invoice.CustomerId,
            invoice.InvoiceNumber,
            invoice.Status,
            invoice.CreatedAt,
            invoice.DueDate,
            invoice.TotalIncludingTax,
            invoice.PaidAmount,
            invoice.RemainingAmount);
    }

    private static InvoiceDto MapToDto(Invoice invoice)
    {
        return new InvoiceDto(
            invoice.Id,
            invoice.CustomerId,
            invoice.InvoiceNumber,
            invoice.Status,
            invoice.CreatedAt,
            invoice.DueDate,
            invoice.IssuedAt,
            invoice.TotalExcludingTax,
            invoice.TotalVat,
            invoice.TotalIncludingTax,
            invoice.PaidAmount,
            invoice.RemainingAmount,
            invoice.Lines.Select(MapLineToDto).ToList(),
            invoice.Payments.Select(MapPaymentToDto).ToList());
    }
}
