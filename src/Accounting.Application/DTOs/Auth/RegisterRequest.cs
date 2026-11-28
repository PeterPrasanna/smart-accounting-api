
using System.ComponentModel.DataAnnotations;
using Accounting.Application.Security;

namespace Accounting.Application.DTOs.Auth;

public record RegisterRequest(
    [Required]
    [EmailAddress]
    [StringLength(254)]
    string Email,

    [Required]
    [StringLength(100)]
    string FirstName,

    [Required]
    [StringLength(100)]
    string LastName,

    [Required]
    [StringLength(128, MinimumLength = 12)]
    string Password,

    [Required]
    string Role = Roles.Reader);
