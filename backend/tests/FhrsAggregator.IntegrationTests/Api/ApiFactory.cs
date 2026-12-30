using FhrsAggregator.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace FhrsAggregator.IntegrationTests.Api;

/// <summary>Runs the real API pipeline with the repositories replaced by mocks.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string PopulateSecret = "test-populate-secret";

    public IRegionRepository Regions { get; } = Substitute.For<IRegionRepository>();
    public ICountryRepository Countries { get; } = Substitute.For<ICountryRepository>();
    public IBusinessTypeRepository BusinessTypes { get; } = Substitute.For<IBusinessTypeRepository>();
    public ILocalAuthorityRepository Authorities { get; } = Substitute.For<ILocalAuthorityRepository>();
    public IEstablishmentRepository Establishments { get; } = Substitute.For<IEstablishmentRepository>();
    public IScoreDescriptorRepository ScoreDescriptors { get; } = Substitute.For<IScoreDescriptorRepository>();
    public IFhrsApiClient FhrsApiClient { get; } = Substitute.For<IFhrsApiClient>();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder
            .UseSetting("PopulateEndpoint:Secret", PopulateSecret)
            .ConfigureTestServices(services => services
                .AddSingleton(Regions)
                .AddSingleton(Countries)
                .AddSingleton(BusinessTypes)
                .AddSingleton(Authorities)
                .AddSingleton(Establishments)
                .AddSingleton(ScoreDescriptors)
                .AddSingleton(FhrsApiClient));
}
