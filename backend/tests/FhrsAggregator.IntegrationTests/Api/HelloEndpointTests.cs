using System.Net;
using System.Net.Http.Json;
using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Infrastructure;
using FhrsAggregator.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FhrsAggregator.IntegrationTests.Api;

public sealed class HelloEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private sealed record HelloResponse(string Message);

    [Fact]
    public async Task GetHello_ReturnsOkWithExpectedMessage()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/hello");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<HelloResponse>();
        Assert.NotNull(body);
        Assert.Equal("Hello from the .NET 10 API!", body.Message);
    }

    [Fact]
    public void ServiceProvider_ResolvesCleanArchitectureServices()
    {
        using var scope = factory.Services.CreateScope();
        var sp = scope.ServiceProvider;

        Assert.NotNull(sp.GetRequiredService<IDispatcher>());
        Assert.NotNull(sp.GetRequiredService<IEstablishmentRepository>());
        Assert.NotNull(sp.GetRequiredService<ILocalAuthorityRepository>());
        Assert.NotNull(sp.GetRequiredService<IFhrsApiClient>());
        Assert.NotNull(sp.GetRequiredService<IReportGenerator>());
        Assert.NotNull(sp.GetRequiredService<MongoDbContext>());
    }

    [Fact]
    public void MongoDbOptions_UsesEnvironmentVariableOverride_WhenProvided()
    {
        const string expectedConnection = "mongodb://env-override-host:27017";

        using var customFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [DependencyInjection.MongoConnectionStringEnvVar] = expectedConnection
                });
            });
        });

        var options = customFactory.Services.GetRequiredService<IOptions<MongoDbOptions>>().Value;

        Assert.Equal(expectedConnection, options.ConnectionString);
    }
}
