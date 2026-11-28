
using Accounting.Application.DTOs.Invoices;
using Accounting.Application.DTOs.Payments;
using Accounting.Application.Exceptions;
using Accounting.Application.Interfaces;
using Accounting.Application.Services;
using Accounting.Domain.Entities;
using Accounting.Domain.Enums;
using Accounting.Domain.Exceptions;
using Moq;
using Xunit;

namespace Accounting.UnitTests.Application;

public class InvoiceServiceTests
{
    private readonly Mock<IInvoiceRepository> _invoices = new();
    private readonly Mock<ICustomerRepository> _customers = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private readonly InvoiceService _service;

    public InvoiceServiceTests()
    {
        _service = new InvoiceService(
            _invoices.Object,
            _customers.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task CreateAsync_ShouldCreateDraftInvoice()
    {
        var customerId = Guid.NewGuid();

        _customers.Setup(x => x.ExistsAsync(
                customerId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateInvoiceRequest(
            customerId,
            "INV-TEST-001",
            DateTime.UtcNow.AddDays(30));

        var result = await _service.CreateAsync(request);

        Assert.Equal(InvoiceStatus.Draft, result.Status);
        Assert.Equal(customerId, result.CustomerId);
        Assert.Equal(0m, result.TotalIncludingTax);

        _invoices.Verify(
            x => x.AddAsync(
                It.IsAny<Invoice>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        VerifySave(Times.Once());
    }

    [Fact]
    public async Task CreateAsync_ShouldThrow_WhenCustomerNotFound()
    {
        var request = new CreateInvoiceRequest(
            Guid.NewGuid(),
            "INV-TEST-002",
            DateTime.UtcNow.AddDays(30));

        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.CreateAsync(request));

        VerifySave(Times.Never());
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectDuplicateNumber()
    {
        var customerId = Guid.NewGuid();

        _customers.Setup(x => x.ExistsAsync(
                customerId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _invoices.Setup(x => x.ExistsByNumberAsync(
                "INV-DUPLICATE",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateInvoiceRequest(
            customerId,
            "INV-DUPLICATE",
            DateTime.UtcNow.AddDays(30));

        await Assert.ThrowsAsync<ConflictException>(
            () => _service.CreateAsync(request));

        VerifySave(Times.Never());
    }

    [Fact]
    public async Task AddLineAsync_ShouldCalculateTotals()
    {
        var invoice = CreateInvoice();

        var request = new AddInvoiceLineRequest(
            "Development", 2, 100m, 20m);

        var result = await _service.AddLineAsync(
            invoice.Id, request);

        Assert.Single(result.Lines);
        Assert.Equal(200m, result.TotalExcludingTax);
        Assert.Equal(40m, result.TotalVat);
        Assert.Equal(240m, result.TotalIncludingTax);

        VerifySave(Times.Once());
    }

    [Fact]
    public async Task IssueAsync_ShouldIssueInvoice()
    {
        var invoice = CreateInvoice();

        invoice.AddLine("Development", 2, 100m, 20m);

        var result = await _service.IssueAsync(invoice.Id);

        Assert.Equal(InvoiceStatus.Issued, result.Status);
        Assert.NotNull(result.IssuedAt);

        VerifySave(Times.Once());
    }

    [Fact]
    public async Task RegisterPaymentAsync_ShouldAcceptPartialPayment()
    {
        var invoice = CreateIssuedInvoice();

        var request = new RegisterPaymentRequest(
            100m, PaymentMethod.BankTransfer);

        var result = await _service.RegisterPaymentAsync(
            invoice.Id, request);

        Assert.Equal(
            InvoiceStatus.PartiallyPaid,
            result.Status);

        Assert.Equal(100m, result.PaidAmount);
        Assert.Equal(140m, result.RemainingAmount);

        VerifySave(Times.Once());
    }

    [Fact]
    public async Task RegisterPaymentAsync_ShouldMarkInvoiceAsPaid()
    {
        var invoice = CreateIssuedInvoice();

        var request = new RegisterPaymentRequest(
            240m, PaymentMethod.BankTransfer);

        var result = await _service.RegisterPaymentAsync(
            invoice.Id, request);

        Assert.Equal(InvoiceStatus.Paid, result.Status);
        Assert.Equal(0m, result.RemainingAmount);

        VerifySave(Times.Once());
    }

    [Fact]
    public async Task RegisterPaymentAsync_ShouldRejectOverpayment()
    {
        var invoice = CreateIssuedInvoice();

        var request = new RegisterPaymentRequest(
            300m, PaymentMethod.BankTransfer);

        await Assert.ThrowsAsync<DomainException>(
            () => _service.RegisterPaymentAsync(
                invoice.Id, request));

        Assert.Empty(invoice.Payments);

        VerifySave(Times.Never());
    }

    [Fact]
    public async Task CancelAsync_ShouldCancelDraftInvoice()
    {
        var invoice = CreateInvoice();

        var result = await _service.CancelAsync(invoice.Id);

        Assert.Equal(InvoiceStatus.Cancelled, result.Status);

        VerifySave(Times.Once());
    }

    [Fact]
    public async Task CancelAsync_ShouldRejectIssuedInvoice()
    {
        var invoice = CreateIssuedInvoice();

        await Assert.ThrowsAsync<DomainException>(
            () => _service.CancelAsync(invoice.Id));

        VerifySave(Times.Never());
    }

    [Fact]
    public async Task GetAllAsync_ShouldRejectInvalidDateRange()
    {
        var filter = new InvoiceFilter
        {
            DueDateFrom = DateTime.UtcNow.AddDays(30),
            DueDateTo = DateTime.UtcNow
        };

        await Assert.ThrowsAsync<DomainException>(
            () => _service.GetAllAsync(filter));
    }

    private Invoice CreateInvoice()
    {
        var invoice = new Invoice(
            Guid.NewGuid(),
            $"INV-{Guid.NewGuid():N}",
            DateTime.UtcNow.AddDays(30));

        _invoices.Setup(x => x.GetByIdAsync(
                invoice.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(invoice);

        return invoice;
    }

    private Invoice CreateIssuedInvoice()
    {
        var invoice = CreateInvoice();

        invoice.AddLine("Development", 2, 100m, 20m);

        invoice.Issue();

        return invoice;
    }

    private void VerifySave(Times times)
    {
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            times);
    }
}
