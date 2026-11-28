
using System.ComponentModel.DataAnnotations;
using Accounting.Domain.Enums;

namespace Accounting.Application.DTOs.Payments;

public record RegisterPaymentRequest(
    [Range(
        typeof(decimal),
        "0.01",
        "9999999999999999.99",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true)]
    decimal Amount,

    [EnumDataType(typeof(PaymentMethod))]
    PaymentMethod Method);
