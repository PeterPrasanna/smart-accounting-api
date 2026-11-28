
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Accounting.Application.DTOs.Customers;
using Accounting.Application.DTOs.Invoices;
using Accounting.Application.DTOs.Payments;
using Accounting.Domain.Enums;
using Accounting.IntegrationTests.Infrastructure;
using Xunit;

namespace Accounting.IntegrationTests.Invoices;

[Collection("IntegrationTests")]
public class InvoicesApiTests : IntegrationTestBase
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            Converters =
            {
                new JsonStringEnumConverter(
                    allowIntegerValues: false)
            }
        };

    public InvoicesApiTests(AccountingApiFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task Invoice_ShouldCompleteFullLifecycle()
    {
        await AuthenticateAsAdminAsync();

        var invoice = await CreateInvoiceAsync();

        Assert.Equal(InvoiceStatus.Draft, invoice.Status);

        invoice = await AddLineAsync(invoice.Id);

        Assert.Equal(200m, invoice.TotalExcludingTax);
        Assert.Equal(40m, invoice.TotalVat);
        Assert.Equal(240m, invoice.TotalIncludingTax);

        invoice = await IssueInvoiceAsync(invoice.Id);

        Assert.Equal(InvoiceStatus.Issued, invoice.Status);
        Assert.NotNull(invoice.IssuedAt);

        invoice = await RegisterPaymentAsync(invoice.Id, 100m);

        Assert.Equal(
            InvoiceStatus.PartiallyPaid, invoice.Status);

        Assert.Equal(100m, invoice.PaidAmount);
        Assert.Equal(140m, invoice.RemainingAmount);

        invoice = await RegisterPaymentAsync(invoice.Id, 140m);

        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
        Assert.Equal(240m, invoice.PaidAmount);
        Assert.Equal(0m, invoice.RemainingAmount);

        var persisted = await Client.GetFromJsonAsync<InvoiceDto>(
            $"/api/v1/invoices/{invoice.Id}", JsonOptions);

        Assert.NotNull(persisted);
        Assert.Equal(InvoiceStatus.Paid, persisted.Status);
        Assert.Equal(2, persisted.Payments.Count);
        Assert.Equal(240m, persisted.PaidAmount);
    }

    [Fact]
    public async Task Create_ShouldReturn404_WhenCustomerDoesNotExist()
    {
        await AuthenticateAsAdminAsync();

        var request = new CreateInvoiceRequest(
            Guid.NewGuid(),
            $"INV-{Guid.NewGuid():N}",
            DateTime.UtcNow.AddDays(30));

        using var response = await Client.PostAsJsonAsync(
            "/api/v1/invoices", request, JsonOptions);

        Assert.Equal(
            HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_ShouldReturn409_WhenNumberAlreadyExists()
    {
        await AuthenticateAsAdminAsync();

        var invoice = await CreateInvoiceAsync();

        var request = new CreateInvoiceRequest(
            invoice.CustomerId,
            invoice.InvoiceNumber,
            DateTime.UtcNow.AddDays(30));

        using var response = await Client.PostAsJsonAsync(
            "/api/v1/invoices", request, JsonOptions);

        Assert.Equal(
            HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Issue_ShouldReturn400_WhenInvoiceHasNoLines()
    {
        await AuthenticateAsAdminAsync();

        var invoice = await CreateInvoiceAsync();

        using var response = await Client.PostAsync(
            $"/api/v1/invoices/{invoice.Id}/issue", null);

        Assert.Equal(
            HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddLine_ShouldReturn400_WhenInvoiceIsIssued()
    {
        await AuthenticateAsAdminAsync();

        var invoice = await CreateInvoiceAsync();

        await AddLineAsync(invoice.Id);
        await IssueInvoiceAsync(invoice.Id);

        var request = new AddInvoiceLineRequest(
            "Additional service", 1, 100m, 20m);

        using var response = await Client.PostAsJsonAsync(
            $"/api/v1/invoices/{invoice.Id}/lines",
            request,
            JsonOptions);

        Assert.Equal(
            HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Payment_ShouldReturn400_WhenAmountExceedsBalance()
    {
        await AuthenticateAsAdminAsync();

        var invoice = await CreateInvoiceAsync();

        await AddLineAsync(invoice.Id);
        await IssueInvoiceAsync(invoice.Id);

        var request = new RegisterPaymentRequest(
            300m, PaymentMethod.BankTransfer);

        using var response = await Client.PostAsJsonAsync(
            $"/api/v1/invoices/{invoice.Id}/payments",
            request,
            JsonOptions);

        Assert.Equal(
            HttpStatusCode.BadRequest, response.StatusCode);

        var persisted = await Client.GetFromJsonAsync<InvoiceDto>(
            $"/api/v1/invoices/{invoice.Id}", JsonOptions);

        Assert.NotNull(persisted);
        Assert.Equal(0m, persisted.PaidAmount);
        Assert.Empty(persisted.Payments);
        Assert.Equal(InvoiceStatus.Issued, persisted.Status);
    }

    [Fact]
    public async Task Cancel_ShouldCancelDraftInvoice()
    {
        await AuthenticateAsAdminAsync();

        var invoice = await CreateInvoiceAsync();

        using var response = await Client.PostAsync(
            $"/api/v1/invoices/{invoice.Id}/cancel", null);

        var cancelled = await ReadInvoiceAsync(response);

        Assert.Equal(
            InvoiceStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public async Task Cancel_ShouldReturn400_WhenInvoiceIsIssued()
    {
        await AuthenticateAsAdminAsync();

        var invoice = await CreateInvoiceAsync();

        await AddLineAsync(invoice.Id);
        await IssueInvoiceAsync(invoice.Id);

        using var response = await Client.PostAsync(
            $"/api/v1/invoices/{invoice.Id}/cancel", null);

        Assert.Equal(
            HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<InvoiceDto> CreateInvoiceAsync()
    {
        var uniqueId = Guid.NewGuid().ToString("N");

        var customerRequest = new CreateCustomerRequest(
            $"Company-{uniqueId}",
            $"{uniqueId}@integration.test");

        using var customerResponse =
            await Client.PostAsJsonAsync(
                "/api/v1/customers",
                customerRequest,
                JsonOptions);

        customerResponse.EnsureSuccessStatusCode();

        var customer = await customerResponse.Content
            .ReadFromJsonAsync<CustomerDto>(JsonOptions);

        Assert.NotNull(customer);

        var invoiceRequest = new CreateInvoiceRequest(
            customer.Id,
            $"INV-{uniqueId}",
            DateTime.UtcNow.AddDays(30));

        using var invoiceResponse =
            await Client.PostAsJsonAsync(
                "/api/v1/invoices",
                invoiceRequest,
                JsonOptions);

        Assert.Equal(
            HttpStatusCode.Created, invoiceResponse.StatusCode);

        return await ReadInvoiceAsync(invoiceResponse);
    }

    private async Task<InvoiceDto> AddLineAsync(Guid invoiceId)
    {
        var request = new AddInvoiceLineRequest(
            "Backend development", 2, 100m, 20m);

        using var response = await Client.PostAsJsonAsync(
            $"/api/v1/invoices/{invoiceId}/lines",
            request,
            JsonOptions);

        return await ReadInvoiceAsync(response);
    }

    private async Task<InvoiceDto> IssueInvoiceAsync(Guid invoiceId)
    {
        using var response = await Client.PostAsync(
            $"/api/v1/invoices/{invoiceId}/issue", null);

        return await ReadInvoiceAsync(response);
    }

    private async Task<InvoiceDto> RegisterPaymentAsync(
        Guid invoiceId, decimal amount)
    {
        var request = new RegisterPaymentRequest(
            amount, PaymentMethod.BankTransfer);

        using var response = await Client.PostAsJsonAsync(
            $"/api/v1/invoices/{invoiceId}/payments",
            request,
            JsonOptions);

        return await ReadInvoiceAsync(response);
    }

    private static async Task<InvoiceDto> ReadInvoiceAsync(
        HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();

        var invoice = await response.Content
            .ReadFromJsonAsync<InvoiceDto>(JsonOptions);

        Assert.NotNull(invoice);

        return invoice;
    }


    [Theory]
    [InlineData("fr-FR")]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    public async Task AddLine_ShouldAcceptDecimals_RegardlessOfCulture(
        string cultureName)
    {
        var originalCulture =
            System.Globalization.CultureInfo.CurrentCulture;

        var originalUiCulture =
            System.Globalization.CultureInfo.CurrentUICulture;

        try
        {
            var culture =
                System.Globalization.CultureInfo.GetCultureInfo(
                    cultureName);

            System.Globalization.CultureInfo.CurrentCulture =
                culture;

            System.Globalization.CultureInfo.CurrentUICulture =
                culture;

            await AuthenticateAsAdminAsync();

            var invoice = await CreateInvoiceAsync();

            var request = new AddInvoiceLineRequest(
                "Technical consulting",
                2,
                150.50m,
                20.50m);

            using var response = await Client.PostAsJsonAsync(
                $"/api/v1/invoices/{invoice.Id}/lines",
                request,
                JsonOptions);

            Assert.Equal(
                HttpStatusCode.OK, response.StatusCode);

            var result = await ReadInvoiceAsync(response);

            Assert.Equal(301m, result.TotalExcludingTax);
            Assert.Equal(61.71m, result.TotalVat);
            Assert.Equal(362.71m, result.TotalIncludingTax);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture =
                originalCulture;

            System.Globalization.CultureInfo.CurrentUICulture =
                originalUiCulture;
        }
    }

    [Theory]
    [InlineData(-1, 20)]
    [InlineData(100, -1)]
    [InlineData(100, 101)]
    public async Task AddLine_ShouldReturn400_WhenDecimalIsInvalid(
        int unitPrice,
        int vatRate)
    {
        await AuthenticateAsAdminAsync();

        var invoice = await CreateInvoiceAsync();

        var request = new AddInvoiceLineRequest(
            "Invalid line",
            1,
            unitPrice,
            vatRate);

        using var response = await Client.PostAsJsonAsync(
            $"/api/v1/invoices/{invoice.Id}/lines",
            request,
            JsonOptions);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Payment_ShouldRejectMoreThanTwoDecimalPlaces()
    {
        await AuthenticateAsAdminAsync();

        var invoice = await CreateInvoiceAsync();

        await AddLineAsync(invoice.Id);
        await IssueInvoiceAsync(invoice.Id);

        var request = new RegisterPaymentRequest(
            10.123m,
            PaymentMethod.BankTransfer);

        using var response = await Client.PostAsJsonAsync(
            $"/api/v1/invoices/{invoice.Id}/payments",
            request,
            JsonOptions);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

}
