
using Accounting.Application.DTOs.Payments;
using Accounting.Domain.Enums;

namespace Accounting.Application.DTOs.Invoices;

public record InvoiceDto(
    Guid Id,
    Guid CustomerId,
    string InvoiceNumber,
    InvoiceStatus Status,
    DateTime CreatedAt,
    DateTime DueDate,
    DateTime? IssuedAt,
    decimal TotalExcludingTax,
    decimal TotalVat,
    decimal TotalIncludingTax,
    decimal PaidAmount,
    decimal RemainingAmount,
    IReadOnlyList<InvoiceLineDto> Lines,
    IReadOnlyList<PaymentDto> Payments);
