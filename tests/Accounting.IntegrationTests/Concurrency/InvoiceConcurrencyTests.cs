
using Accounting.Domain.Entities;
using Accounting.Domain.Enums;
using Accounting.Infrastructure.Persistence;
using Accounting.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Accounting.IntegrationTests.Concurrency;

[Collection("IntegrationTests")]
public class InvoiceConcurrencyTests
{
    private readonly AccountingApiFactory _factory;

    public InvoiceConcurrencyTests(
        AccountingApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ConcurrentPayments_ShouldRejectSecondPayment()
    {
        var invoiceId = await CreateIssuedInvoiceAsync();

        await using var scopeA =
            _factory.Services.CreateAsyncScope();

        await using var scopeB =
            _factory.Services.CreateAsyncScope();

        var contextA = scopeA.ServiceProvider
            .GetRequiredService<AccountingDbContext>();

        var contextB = scopeB.ServiceProvider
            .GetRequiredService<AccountingDbContext>();

        // Both transactions read the same invoice version.
        var invoiceA = await LoadInvoiceAsync(
            contextA, invoiceId);

        var invoiceB = await LoadInvoiceAsync(
            contextB, invoiceId);

        var versionA = contextA.Entry(invoiceA)
            .Property<byte[]>("RowVersion").OriginalValue;

        var versionB = contextB.Entry(invoiceB)
            .Property<byte[]>("RowVersion").OriginalValue;

        Assert.Equal(versionA, versionB);

        // Both payments are individually valid.
        invoiceA.RegisterPayment(
            200m, PaymentMethod.BankTransfer);

        invoiceB.RegisterPayment(
            200m, PaymentMethod.BankTransfer);

        // First transaction succeeds.
        await contextA.SaveChangesAsync();

        // Second transaction uses a stale RowVersion.
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => contextB.SaveChangesAsync());

        // Verify persisted data using a fresh context.
        await using var verificationScope =
            _factory.Services.CreateAsyncScope();

        var verificationContext =
            verificationScope.ServiceProvider
                .GetRequiredService<AccountingDbContext>();

        var persisted = await LoadInvoiceAsync(
            verificationContext, invoiceId);

        Assert.Single(persisted.Payments);
        Assert.Equal(200m, persisted.PaidAmount);
        Assert.Equal(40m, persisted.RemainingAmount);

        Assert.Equal(
            InvoiceStatus.PartiallyPaid,
            persisted.Status);
    }

    [Fact]
    public async Task ConcurrentPartialPayments_ShouldDetectConflict()
    {
        var invoiceId = await CreateIssuedInvoiceAsync(
            initialPayment: 40m);

        await using var scopeA =
            _factory.Services.CreateAsyncScope();

        await using var scopeB =
            _factory.Services.CreateAsyncScope();

        var contextA = scopeA.ServiceProvider
            .GetRequiredService<AccountingDbContext>();

        var contextB = scopeB.ServiceProvider
            .GetRequiredService<AccountingDbContext>();

        var invoiceA = await LoadInvoiceAsync(
            contextA, invoiceId);

        var invoiceB = await LoadInvoiceAsync(
            contextB, invoiceId);

        Assert.Equal(
            InvoiceStatus.PartiallyPaid,
            invoiceA.Status);

        Assert.Equal(
            InvoiceStatus.PartiallyPaid,
            invoiceB.Status);

        invoiceA.RegisterPayment(
            50m, PaymentMethod.BankTransfer);

        invoiceB.RegisterPayment(
            60m, PaymentMethod.BankTransfer);

        // Status remains unchanged in both transactions.
        Assert.Equal(
            InvoiceStatus.PartiallyPaid,
            invoiceA.Status);

        Assert.Equal(
            InvoiceStatus.PartiallyPaid,
            invoiceB.Status);

        await contextA.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => contextB.SaveChangesAsync());

        await using var verificationScope =
            _factory.Services.CreateAsyncScope();

        var context = verificationScope.ServiceProvider
            .GetRequiredService<AccountingDbContext>();

        var persisted = await LoadInvoiceAsync(
            context, invoiceId);

        Assert.Equal(2, persisted.Payments.Count);
        Assert.Equal(90m, persisted.PaidAmount);
        Assert.Equal(150m, persisted.RemainingAmount);
    }

    [Fact]
    public async Task ConcurrentInvoiceLines_ShouldDetectConflict()
    {
        var invoiceId = await CreateDraftInvoiceAsync();

        await using var scopeA =
            _factory.Services.CreateAsyncScope();

        await using var scopeB =
            _factory.Services.CreateAsyncScope();

        var contextA = scopeA.ServiceProvider
            .GetRequiredService<AccountingDbContext>();

        var contextB = scopeB.ServiceProvider
            .GetRequiredService<AccountingDbContext>();

        var invoiceA = await LoadInvoiceAsync(
            contextA, invoiceId);

        var invoiceB = await LoadInvoiceAsync(
            contextB, invoiceId);

        invoiceA.AddLine(
            "Backend development", 2, 100m, 20m);

        invoiceB.AddLine(
            "Technical consulting", 1, 500m, 20m);

        await contextA.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => contextB.SaveChangesAsync());

        await using var verificationScope =
            _factory.Services.CreateAsyncScope();

        var context = verificationScope.ServiceProvider
            .GetRequiredService<AccountingDbContext>();

        var persisted = await LoadInvoiceAsync(
            context, invoiceId);

        Assert.Single(persisted.Lines);
        Assert.Equal(240m, persisted.TotalIncludingTax);
        Assert.Equal(InvoiceStatus.Draft, persisted.Status);
    }

    private async Task<Guid> CreateDraftInvoiceAsync()
    {
        await using var scope =
            _factory.Services.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<AccountingDbContext>();

        var uniqueId = Guid.NewGuid().ToString("N");

        var customer = new Customer(
            $"Concurrency-{uniqueId}",
            $"{uniqueId}@integration.test");

        var invoice = new Invoice(
            customer.Id,
            $"INV-{uniqueId}",
            DateTime.UtcNow.AddDays(30));

        context.Customers.Add(customer);
        context.Invoices.Add(invoice);

        await context.SaveChangesAsync();

        return invoice.Id;
    }

    private async Task<Guid> CreateIssuedInvoiceAsync(
        decimal initialPayment = 0m)
    {
        var invoiceId = await CreateDraftInvoiceAsync();

        await using var scope =
            _factory.Services.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<AccountingDbContext>();

        var invoice = await LoadInvoiceAsync(
            context, invoiceId);

        invoice.AddLine(
            "Backend development", 2, 100m, 20m);

        invoice.Issue();

        if (initialPayment > 0m)
        {
            invoice.RegisterPayment(
                initialPayment,
                PaymentMethod.BankTransfer);
        }

        await context.SaveChangesAsync();

        return invoice.Id;
    }

    private static Task<Invoice> LoadInvoiceAsync(
        AccountingDbContext context,
        Guid invoiceId)
    {
        return context.Invoices
            .Include(x => x.Lines)
            .Include(x => x.Payments)
            .AsSplitQuery()
            .SingleAsync(x => x.Id == invoiceId);
    }
}
