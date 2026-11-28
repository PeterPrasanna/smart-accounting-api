
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Accounting.Application.DTOs.Auth;
using Xunit;

namespace Accounting.IntegrationTests.Infrastructure;

[Collection("IntegrationTests")]
public abstract class IntegrationTestBase : IDisposable
{
    protected readonly AccountingApiFactory Factory;

    protected readonly HttpClient Client;

    protected IntegrationTestBase(
        AccountingApiFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected async Task AuthenticateAsAdminAsync()
    {
        var request = new LoginRequest(
            AccountingApiFactory.AdminEmail,
            AccountingApiFactory.AdminPassword);

        using var response = await Client.PostAsJsonAsync(
            "/api/v1/auth/login", request);

        response.EnsureSuccessStatusCode();

        var auth = await response.Content
            .ReadFromJsonAsync<AuthResponse>();

        Assert.NotNull(auth);

        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", auth.AccessToken);
    }

    protected void ClearAuthentication()
    {
        Client.DefaultRequestHeaders.Authorization = null;
    }

    public void Dispose()
    {
        Client.Dispose();
    }
}
