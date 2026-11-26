
using Accounting.Domain.Exceptions;

namespace Accounting.Domain.Entities;

public class Customer
{
    public Guid Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string Email { get; private set; } = null!;

    public string? Siret { get; private set; }

    public DateTime CreatedAt { get; private set; }

    // Required by Entity Framework Core.
    private Customer() { }

    public Customer(string name, string email, string? siret = null)
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;

        Update(name, email, siret);
    }

    public void Update(string name, string email, string? siret)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Customer name is required.");

        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Customer email is required.");

        if (!System.Net.Mail.MailAddress.TryCreate(email, out _))
            throw new DomainException("Invalid email address.");

        if (!string.IsNullOrWhiteSpace(siret) &&
            (siret.Length != 14 ||
             !siret.All(c => c >= '0' && c <= '9')))
        {
            throw new DomainException("SIRET must contain 14 digits.");
        }

        Name = name.Trim();
        Email = email.Trim();
        Siret = string.IsNullOrWhiteSpace(siret) ? null : siret;
    }
}
