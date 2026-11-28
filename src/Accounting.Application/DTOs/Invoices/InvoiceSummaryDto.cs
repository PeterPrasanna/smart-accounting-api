
using Accounting.Domain.Enums;

namespace Accounting.Application.DTOs.Invoices;

public record InvoiceSummaryDto(
    Guid Id,
    Guid CustomerId,
    string InvoiceNumber,
    InvoiceStatus Status,
    DateTime CreatedAt,
    DateTime DueDate,
    decimal TotalIncludingTax,
    decimal PaidAmount,
    decimal RemainingAmount);
