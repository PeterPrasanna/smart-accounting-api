
using System.Net;
using System.Net.Http.Json;
using Accounting.Application.DTOs.Customers;
using Accounting.Application.DTOs.Common;
using Accounting.IntegrationTests.Infrastructure;
using Xunit;

namespace Accounting.IntegrationTests.Customers;

[Collection("IntegrationTests")]
public class CustomersApiTests : IntegrationTestBase
{
    public CustomersApiTests(AccountingApiFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task Create_ShouldPersistCustomer()
    {
        await AuthenticateAsAdminAsync();

        var customer = await CreateCustomerAsync();

        var response = await Client.GetAsync(
            $"/api/v1/customers/{customer.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var persisted = await response.Content
            .ReadFromJsonAsync<CustomerDto>();

        Assert.NotNull(persisted);
        Assert.Equal(customer.Id, persisted.Id);
        Assert.Equal(customer.Name, persisted.Name);
        Assert.Equal(customer.Email, persisted.Email);
    }

    [Fact]
    public async Task GetById_ShouldReturn404_WhenCustomerDoesNotExist()
    {
        await AuthenticateAsAdminAsync();

        var response = await Client.GetAsync(
            $"/api/v1/customers/{Guid.NewGuid()}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_ShouldReturn400_WhenEmailIsInvalid()
    {
        await AuthenticateAsAdminAsync();

        var request = new CreateCustomerRequest(
            "Invalid Customer",
            "invalid-email");

        var response = await Client.PostAsJsonAsync(
            "/api/v1/customers", request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Update_ShouldPersistChanges()
    {
        await AuthenticateAsAdminAsync();

        var customer = await CreateCustomerAsync();

        var request = new UpdateCustomerRequest(
            "Updated Company",
            "updated@integration.test");

        var response = await Client.PutAsJsonAsync(
            $"/api/v1/customers/{customer.Id}", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await Client.GetFromJsonAsync<CustomerDto>(
            $"/api/v1/customers/{customer.Id}");

        Assert.NotNull(updated);
        Assert.Equal(request.Name, updated.Name);
        Assert.Equal(request.Email, updated.Email);
    }

    [Fact]
    public async Task Delete_ShouldRemoveCustomer()
    {
        await AuthenticateAsAdminAsync();

        var customer = await CreateCustomerAsync();

        var response = await Client.DeleteAsync(
            $"/api/v1/customers/{customer.Id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        var getResponse = await Client.GetAsync(
            $"/api/v1/customers/{customer.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            getResponse.StatusCode);
    }

    [Fact]
    public async Task GetAll_ShouldReturnPaginatedCustomers()
    {
        await AuthenticateAsAdminAsync();

        var prefix = $"Pagination-{Guid.NewGuid():N}";

        for (var i = 0; i < 3; i++)
        {
            await CreateCustomerAsync($"{prefix}-{i}");
        }

        var result = await Client.GetFromJsonAsync<
            PagedResult<CustomerDto>>(
            $"/api/v1/customers?page=1&pageSize=2&search={prefix}");

        Assert.NotNull(result);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
        Assert.True(result.HasNextPage);
    }

    private async Task<CustomerDto> CreateCustomerAsync(
        string? name = null)
    {
        var uniqueId = Guid.NewGuid().ToString("N");

        var request = new CreateCustomerRequest(
            name ?? $"Company-{uniqueId}",
            $"{uniqueId}@integration.test");

        var response = await Client.PostAsJsonAsync(
            "/api/v1/customers", request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var customer = await response.Content
            .ReadFromJsonAsync<CustomerDto>();

        Assert.NotNull(customer);

        return customer;
    }
}
