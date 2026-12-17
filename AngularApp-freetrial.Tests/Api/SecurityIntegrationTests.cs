using System.Net;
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
}
