using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AngularApp_freetrial.Server.Modules.Identity.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace AngularApp_freetrial.Tests.Api;

public class SecurityIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public SecurityIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Jwt:SigningKey", "integration-test-super-secret-key-32chars");
            builder.UseSetting("Jwt:Issuer", "AngularApp.Server");
            builder.UseSetting("Jwt:Audience", "AngularApp.Client");
            builder.UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=5432;Database=appdb;Username=postgres;Password=DevPassword123!");
            builder.UseSetting("ConnectionStrings:Redis", "127.0.0.1:6379");
        });
    }

    [Fact]
    public async Task GetOrders_WhenUnauthenticated_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/orders");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task HangfireDashboard_WhenUnauthenticated_IsBlocked()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/hangfire");

        Assert.True(
            response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden,
            $"Expected 401 or 403 for unauthenticated /hangfire, got {(int)response.StatusCode} ({response.StatusCode}).");
    }

    [Fact]
    public async Task GoogleConfig_ReturnsOk()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/auth/google-config");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task MobileClient_RegisterRefreshAndAccessOrders_WithBearerToken()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });
        client.DefaultRequestHeaders.Add("X-Client-Type", "mobile");

        var email = $"mobile-{Guid.NewGuid():N}@novagear.test";
        var registerResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, "Mobile Tester", "StrongPass123!"));

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        var registered = await registerResponse.Content.ReadFromJsonAsync<AuthUserResponse>();
        Assert.NotNull(registered);
        Assert.False(string.IsNullOrWhiteSpace(registered.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(registered.RefreshToken));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", registered.AccessToken);

        var ordersResponse = await client.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.OK, ordersResponse.StatusCode);

        var refreshResponse = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequest(registered.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        var refreshed = await refreshResponse.Content.ReadFromJsonAsync<AuthUserResponse>();
        Assert.NotNull(refreshed);
        Assert.False(string.IsNullOrWhiteSpace(refreshed.AccessToken));
        Assert.NotEqual(registered.RefreshToken, refreshed.RefreshToken);
    }
}
