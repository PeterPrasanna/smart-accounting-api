
using System.ComponentModel.DataAnnotations;

namespace Accounting.Application.DTOs.Invoices;

public record AddInvoiceLineRequest(
    [Required]
    [StringLength(500)]
    string Description,

    [Range(1, int.MaxValue)]
    int Quantity,

    [Range(
        typeof(decimal),
        "0",
        "99999999999999.9999",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true)]
    decimal UnitPrice,

    [Range(
        typeof(decimal),
        "0",
        "100",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true)]
    decimal VatRate);
