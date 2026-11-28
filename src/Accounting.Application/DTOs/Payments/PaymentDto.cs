
using Accounting.Domain.Enums;

namespace Accounting.Application.DTOs.Payments;

public record PaymentDto(
    Guid Id,
    Guid InvoiceId,
    decimal Amount,
    PaymentMethod Method,
    DateTime PaymentDate);
