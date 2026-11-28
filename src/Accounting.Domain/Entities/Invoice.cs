
using Accounting.Domain.Enums;
using Accounting.Domain.Exceptions;

namespace Accounting.Domain.Entities;

public class Invoice
{
    private readonly List<InvoiceLine> _lines = new();
    private readonly List<Payment> _payments = new();

    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public string InvoiceNumber { get; private set; } = null!;

    public InvoiceStatus Status { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime DueDate { get; private set; }

    public DateTime? IssuedAt { get; private set; }

    public Guid Revision { get; private set; } = Guid.NewGuid();

    public IReadOnlyCollection<InvoiceLine> Lines =>
        _lines.AsReadOnly();

    public IReadOnlyCollection<Payment> Payments =>
        _payments.AsReadOnly();

    public decimal TotalExcludingTax =>
        _lines.Sum(line => line.TotalExcludingTax);

    public decimal TotalVat =>
        _lines.Sum(line => line.VatAmount);

    public decimal TotalIncludingTax =>
        _lines.Sum(line => line.TotalIncludingTax);

    public decimal PaidAmount =>
        _payments.Sum(payment => payment.Amount);

    public decimal RemainingAmount =>
        TotalIncludingTax - PaidAmount;

    private Invoice() { }

    public Invoice(
        Guid customerId,
        string invoiceNumber,
        DateTime dueDate)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("Customer is required.");

        if (string.IsNullOrWhiteSpace(invoiceNumber))
            throw new DomainException("Invoice number is required.");

        if (dueDate.Date < DateTime.UtcNow.Date)
            throw new DomainException("Invalid due date.");

        Id = Guid.NewGuid();
        CustomerId = customerId;
        InvoiceNumber = invoiceNumber.Trim();
        DueDate = dueDate;
        CreatedAt = DateTime.UtcNow;
        Status = InvoiceStatus.Draft;
    }

    public void AddLine(
        string description,
        int quantity,
        decimal unitPrice,
        decimal vatRate)
    {
        EnsureDraft();

        var line = new InvoiceLine(
            Id,
            description,
            quantity,
            unitPrice,
            vatRate);

        _lines.Add(line);

        MarkAsModified();
    }

    public void RemoveLine(Guid lineId)
    {
        EnsureDraft();

        var line = _lines.FirstOrDefault(x => x.Id == lineId);

        if (line is null)
            throw new DomainException("Invoice line not found.");

        _lines.Remove(line);

        MarkAsModified();
    }

    public void Issue()
    {
        EnsureDraft();

        if (_lines.Count == 0)
            throw new DomainException(
                "An invoice must contain at least one line.");

        if (TotalIncludingTax <= 0)
            throw new DomainException(
                "Invoice total must be positive.");

        if (DueDate.Date < DateTime.UtcNow.Date)
            throw new DomainException("Invoice due date has passed.");

        Status = InvoiceStatus.Issued;
        IssuedAt = DateTime.UtcNow;

        MarkAsModified();
    }

    public void RegisterPayment(
        decimal amount,
        PaymentMethod method)
    {
        if (Status != InvoiceStatus.Issued &&
            Status != InvoiceStatus.PartiallyPaid)
        {
            throw new DomainException(
                "This invoice cannot receive payments.");
        }

        if (amount <= 0)
            throw new DomainException(
                "Payment must be positive.");

        if (amount > RemainingAmount)
            throw new DomainException(
                "Payment exceeds the remaining amount.");

        var payment = new Payment(Id, amount, method);

        _payments.Add(payment);

        Status = RemainingAmount == 0
            ? InvoiceStatus.Paid
            : InvoiceStatus.PartiallyPaid;

        MarkAsModified();
    }

    public void Cancel()
    {
        EnsureDraft();

        Status = InvoiceStatus.Cancelled;

        MarkAsModified();
    }

    private void EnsureDraft()
    {
        if (Status != InvoiceStatus.Draft)
            throw new DomainException(
                "Only draft invoices can be modified.");
    }

    private void MarkAsModified()
    {
        Revision = Guid.NewGuid();
    }
}
