
using System.ComponentModel.DataAnnotations;

namespace Accounting.Application.DTOs.Auth;

public record LoginRequest(
    [Required]
    [EmailAddress]
    [StringLength(254)]
    string Email,

    [Required]
    [StringLength(128)]
    string Password);
