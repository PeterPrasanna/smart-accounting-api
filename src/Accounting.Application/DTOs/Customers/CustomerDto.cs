
namespace Accounting.Application.DTOs.Customers;

public record CustomerDto(
    Guid Id,
    string Name,
    string Email,
    string? Siret,
    DateTime CreatedAt);
