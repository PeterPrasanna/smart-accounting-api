
using System.Net;
using System.Net.Http.Json;
using Accounting.Application.DTOs.Auth;
using Accounting.Application.Security;
using Accounting.IntegrationTests.Infrastructure;
using Xunit;

namespace Accounting.IntegrationTests.Authentication;

[Collection("IntegrationTests")]
public class AuthTests : IntegrationTestBase
{
    public AuthTests(AccountingApiFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task Login_ShouldReturnJwt_WhenCredentialsAreValid()
    {
        var request = new LoginRequest(
            AccountingApiFactory.AdminEmail,
            AccountingApiFactory.AdminPassword);

        var response = await Client.PostAsJsonAsync(
            "/api/v1/auth/login", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var auth = await response.Content
            .ReadFromJsonAsync<AuthResponse>();

        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.Equal("Bearer", auth.TokenType);
        Assert.Contains(Roles.Admin, auth.User.Roles);
        Assert.True(auth.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_ShouldReturn401_WhenPasswordIsInvalid()
    {
        var request = new LoginRequest(
            AccountingApiFactory.AdminEmail,
            "InvalidPassword123!");

        var response = await Client.PostAsJsonAsync(
            "/api/v1/auth/login", request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Customers_ShouldReturn401_WithoutToken()
    {
        var response = await Client.GetAsync(
            "/api/v1/customers");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Me_ShouldReturnAuthenticatedUser()
    {
        await AuthenticateAsAdminAsync();

        var response = await Client.GetAsync(
            "/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await response.Content
            .ReadFromJsonAsync<UserDto>();

        Assert.NotNull(user);

        Assert.Equal(
            AccountingApiFactory.AdminEmail,
            user.Email);

        Assert.Contains(Roles.Admin, user.Roles);
    }

    [Fact]
    public async Task Register_ShouldReturn401_WithoutToken()
    {
        var request = new RegisterRequest(
            "reader@integration.test",
            "Test",
            "Reader",
            "ReaderPassword123!",
            Roles.Reader);

        var response = await Client.PostAsJsonAsync(
            "/api/v1/auth/register", request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Reader_ShouldReadButNotCreateCustomers()
    {
        await AuthenticateAsAdminAsync();

        var email = $"reader-{Guid.NewGuid():N}@integration.test";

        const string password = "ReaderPassword123!";

        var registerRequest = new RegisterRequest(
            email,
            "Test",
            "Reader",
            password,
            Roles.Reader);

        var registerResponse = await Client.PostAsJsonAsync(
            "/api/v1/auth/register", registerRequest);

        Assert.Equal(
            HttpStatusCode.Created,
            registerResponse.StatusCode);

        ClearAuthentication();

        var loginResponse = await Client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, password));

        loginResponse.EnsureSuccessStatusCode();

        var auth = await loginResponse.Content
            .ReadFromJsonAsync<AuthResponse>();

        Assert.NotNull(auth);

        Client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", auth.AccessToken);

        var getResponse = await Client.GetAsync(
            "/api/v1/customers");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var postResponse = await Client.PostAsJsonAsync(
            "/api/v1/customers",
            new
            {
                name = "Forbidden Customer",
                email = "forbidden@integration.test"
            });

        Assert.Equal(
            HttpStatusCode.Forbidden,
            postResponse.StatusCode);
    }
}
