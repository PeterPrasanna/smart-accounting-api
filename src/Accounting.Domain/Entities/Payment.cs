
using Accounting.Domain.Enums;
using Accounting.Domain.Exceptions;

namespace Accounting.Domain.Entities;

public class Payment
{
    public Guid Id { get; private set; }

    public Guid InvoiceId { get; private set; }

    public decimal Amount { get; private set; }

    public PaymentMethod Method { get; private set; }

    public DateTime PaymentDate { get; private set; }

    private Payment() { }

    internal Payment(
        Guid invoiceId,
        decimal amount,
        PaymentMethod method)
    {
        if (amount <= 0)
            throw new DomainException("Payment must be positive.");

        if (decimal.Round(amount, 2) != amount)
            throw new DomainException("Invalid payment precision.");

        if (!Enum.IsDefined(method))
            throw new DomainException("Invalid payment method.");

        Id = Guid.NewGuid();
        InvoiceId = invoiceId;
        Amount = amount;
        Method = method;
        PaymentDate = DateTime.UtcNow;
    }
}
