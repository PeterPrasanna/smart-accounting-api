
namespace Accounting.Application.DTOs.Invoices;

public record InvoiceLineDto(
    Guid Id,
    string Description,
    int Quantity,
    decimal UnitPrice,
    decimal VatRate,
    decimal TotalExcludingTax,
    decimal VatAmount,
    decimal TotalIncludingTax);
