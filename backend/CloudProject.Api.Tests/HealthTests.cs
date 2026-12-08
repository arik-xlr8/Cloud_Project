using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Xunit;

public sealed class HealthTests
{
    private static WebApplicationFactory<Program> Create(string environment = "Development") =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["AllowedHosts"] = "localhost" }));
        });

    [Fact]
    public async Task HealthReturnsStableContractWithoutCloudClaims()
    {
        await using var factory = Create();
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal(new HealthResponse("healthy", "cloud-project-api", "1"),
            await response.Content.ReadFromJsonAsync<HealthResponse>());
        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("azure", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("aws", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnknownApiRouteReturns404()
    {
        await using var factory = Create();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/unknown")).StatusCode);
    }

    [Fact]
    public async Task OpenApiIsAvailableInDevelopment()
    {
        await using var factory = Create();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/openapi/v1.json")).StatusCode);
    }

    [Fact]
    public async Task OpenApiIsNotAvailableInProduction()
    {
        await using var factory = Create("Production");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/openapi/v1.json")).StatusCode);
    }

    [Fact]
    public async Task InvalidConfigurationStopsStartup()
    {
        await using var factory = Create().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Application:Name"] = "" })));
        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }
}
