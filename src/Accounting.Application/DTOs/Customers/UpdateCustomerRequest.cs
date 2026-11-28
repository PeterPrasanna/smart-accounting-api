
using System.ComponentModel.DataAnnotations;

namespace Accounting.Application.DTOs.Customers;

public record UpdateCustomerRequest(
    [Required]
    [StringLength(200)]
    string Name,

    [Required]
    [EmailAddress]
    [StringLength(254)]
    string Email,

    [RegularExpression(
        "^[0-9]{14}$",
        ErrorMessage = "SIRET must contain exactly 14 digits.")]
    string? Siret = null);
