using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Car.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    public ApiFactory()
    {
        // Test-only values. No real secrets; background jobs are off so no database is needed.
        Environment.SetEnvironmentVariable("Jwt__Key", "test-only-signing-key-0123456789-abcdefghijklmnop");
        Environment.SetEnvironmentVariable("Jobs__Enabled", "false");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
    }
}

/// <summary>G1 / C6: no anonymous /api/* endpoint, whatever the design.</summary>
public class EndpointSecurityTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public void Every_api_endpoint_requires_authorization_and_none_allow_anonymous()
    {
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api", StringComparison.OrdinalIgnoreCase)).ToList();

        Assert.NotEmpty(endpoints);
        foreach (var e in endpoints)
        {
            Assert.True(e.Metadata.GetMetadata<IAuthorizeData>() is not null, $"{e.RoutePattern.RawText} has no authorization");
            Assert.True(e.Metadata.GetMetadata<IAllowAnonymous>() is null, $"{e.RoutePattern.RawText} allows anonymous");
        }
    }

    [Fact]
    public void Only_the_documented_public_endpoints_are_anonymous()
    {
        var anonymous = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.RoutePattern.RawText!).ToList();
        Assert.DoesNotContain(anonymous, p => p.StartsWith("/api", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(anonymous, p => p.Contains("openapi", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("/api/v1/cars")]
    [InlineData("/api/v1/dashboard")]
    [InlineData("/api/v1/people")]
    [InlineData("/api/v1/me")]
    [InlineData("/api/v1/does-not-exist")]
    public async Task Anonymous_calls_get_401(string path)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        var res = await client.GetAsync(path);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, res.StatusCode);
    }
}
