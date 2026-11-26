
using Accounting.Domain.Entities;
using Accounting.Domain.Enums;
using Accounting.Domain.Exceptions;
using Xunit;

namespace Accounting.UnitTests.Domain;

public class InvoiceTests
{
    private static Invoice CreateInvoice()
    {
        return new Invoice(
            Guid.NewGuid(),
            "INV-2026-0001",
            DateTime.UtcNow.AddDays(30));
    }

    private static Invoice CreateIssuedInvoice()
    {
        var invoice = CreateInvoice();

        invoice.AddLine("Development services", 2, 100m, 20m);
        invoice.Issue();

        return invoice;
    }

    [Fact]
    public void NewInvoice_ShouldHaveDraftStatus()
    {
        var invoice = CreateInvoice();

        Assert.Equal(InvoiceStatus.Draft, invoice.Status);
    }

    [Fact]
    public void AddLine_ShouldCalculateTotalsCorrectly()
    {
        var invoice = CreateInvoice();

        invoice.AddLine("Development services", 2, 100m, 20m);

        Assert.Equal(200m, invoice.TotalExcludingTax);
        Assert.Equal(40m, invoice.TotalVat);
        Assert.Equal(240m, invoice.TotalIncludingTax);
    }

    [Fact]
    public void AddLine_WithInvalidQuantity_ShouldThrow()
    {
        var invoice = CreateInvoice();

        Assert.Throws<DomainException>(() =>
            invoice.AddLine("Development", 0, 100m, 20m));
    }

    [Fact]
    public void Issue_WithoutLines_ShouldThrow()
    {
        var invoice = CreateInvoice();

        Assert.Throws<DomainException>(() => invoice.Issue());
    }

    [Fact]
    public void Issue_WithValidLines_ShouldUpdateStatus()
    {
        var invoice = CreateIssuedInvoice();

        Assert.Equal(InvoiceStatus.Issued, invoice.Status);
        Assert.NotNull(invoice.IssuedAt);
    }

    [Fact]
    public void AddLine_AfterIssue_ShouldThrow()
    {
        var invoice = CreateIssuedInvoice();

        Assert.Throws<DomainException>(() =>
            invoice.AddLine("Additional service", 1, 50m, 20m));
    }

    [Fact]
    public void RegisterPayment_PartialAmount_ShouldUpdateStatus()
    {
        var invoice = CreateIssuedInvoice();

        invoice.RegisterPayment(100m, PaymentMethod.BankTransfer);

        Assert.Equal(InvoiceStatus.PartiallyPaid, invoice.Status);
        Assert.Equal(100m, invoice.PaidAmount);
        Assert.Equal(140m, invoice.RemainingAmount);
    }

    [Fact]
    public void RegisterPayment_FullAmount_ShouldMarkInvoiceAsPaid()
    {
        var invoice = CreateIssuedInvoice();

        invoice.RegisterPayment(240m, PaymentMethod.BankTransfer);

        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
        Assert.Equal(0m, invoice.RemainingAmount);
    }

    [Fact]
    public void RegisterPayment_MultiplePayments_ShouldMarkInvoiceAsPaid()
    {
        var invoice = CreateIssuedInvoice();

        invoice.RegisterPayment(100m, PaymentMethod.BankTransfer);
        invoice.RegisterPayment(140m, PaymentMethod.CreditCard);

        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
        Assert.Equal(2, invoice.Payments.Count);
        Assert.Equal(240m, invoice.PaidAmount);
    }

    [Fact]
    public void RegisterPayment_ExceedingBalance_ShouldThrow()
    {
        var invoice = CreateIssuedInvoice();

        Assert.Throws<DomainException>(() =>
            invoice.RegisterPayment(300m, PaymentMethod.BankTransfer));
    }

    [Fact]
    public void RegisterPayment_OnDraftInvoice_ShouldThrow()
    {
        var invoice = CreateInvoice();

        Assert.Throws<DomainException>(() =>
            invoice.RegisterPayment(100m, PaymentMethod.BankTransfer));
    }

    [Fact]
    public void Cancel_DraftInvoice_ShouldUpdateStatus()
    {
        var invoice = CreateInvoice();

        invoice.Cancel();

        Assert.Equal(InvoiceStatus.Cancelled, invoice.Status);
    }

    [Fact]
    public void Cancel_IssuedInvoice_ShouldThrow()
    {
        var invoice = CreateIssuedInvoice();

        Assert.Throws<DomainException>(() => invoice.Cancel());
    }
}
