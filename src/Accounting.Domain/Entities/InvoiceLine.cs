
using Accounting.Domain.Exceptions;

namespace Accounting.Domain.Entities;

public class InvoiceLine
{
    public Guid Id { get; private set; }

    public Guid InvoiceId { get; private set; }

    public string Description { get; private set; } = null!;

    public int Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal VatRate { get; private set; }

    public decimal TotalExcludingTax =>
        Math.Round(Quantity * UnitPrice, 2,
            MidpointRounding.AwayFromZero);

    public decimal VatAmount =>
        Math.Round(TotalExcludingTax * VatRate / 100m, 2,
            MidpointRounding.AwayFromZero);

    public decimal TotalIncludingTax =>
        TotalExcludingTax + VatAmount;

    private InvoiceLine() { }

    internal InvoiceLine(
        Guid invoiceId,
        string description,
        int quantity,
        decimal unitPrice,
        decimal vatRate)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Description is required.");

        if (quantity <= 0)
            throw new DomainException("Quantity must be positive.");

        if (unitPrice < 0)
            throw new DomainException("Unit price cannot be negative.");

        if (vatRate < 0 || vatRate > 100)
            throw new DomainException("Invalid VAT rate.");

        Id = Guid.NewGuid();
        InvoiceId = invoiceId;
        Description = description.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
        VatRate = vatRate;
    }
}
