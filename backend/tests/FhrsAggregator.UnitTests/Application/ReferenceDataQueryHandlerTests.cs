using FhrsAggregator.Application.Authorities;
using FhrsAggregator.Application.BusinessTypes;
using FhrsAggregator.Application.Countries;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Application.Regions;
using FhrsAggregator.Domain.Entities;
using NSubstitute;

namespace FhrsAggregator.UnitTests.Application;

public sealed class ReferenceDataQueryHandlerTests
{
    [Fact]
    public async Task GetRegions_ReturnsRepositoryItems()
    {
        Region[] expected = [new() { Id = 3, Name = "London" }];
        var repository = Substitute.For<IRegionRepository>();
        repository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(expected);

        Assert.Same(expected, await new GetRegionsQueryHandler(repository).HandleAsync(new GetRegionsQuery()));
    }

    [Fact]
    public async Task GetCountries_ReturnsRepositoryItems()
    {
        Country[] expected = [new() { Id = 1, Name = "England" }];
        var repository = Substitute.For<ICountryRepository>();
        repository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(expected);

        Assert.Same(expected, await new GetCountriesQueryHandler(repository).HandleAsync(new GetCountriesQuery()));
    }

    [Fact]
    public async Task GetBusinessTypes_ReturnsRepositoryItems()
    {
        BusinessType[] expected = [new() { Id = 1, Name = "Restaurant/Cafe/Canteen" }];
        var repository = Substitute.For<IBusinessTypeRepository>();
        repository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(expected);

        Assert.Same(expected, await new GetBusinessTypesQueryHandler(repository).HandleAsync(new GetBusinessTypesQuery()));
    }

    [Fact]
    public async Task GetAuthorities_ReturnsRepositoryItems()
    {
        Authority[] expected = [new() { Id = 197, Name = "Aberdeen City" }];
        var repository = Substitute.For<ILocalAuthorityRepository>();
        repository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(expected);

        Assert.Same(expected, await new GetAuthoritiesQueryHandler(repository).HandleAsync(new GetAuthoritiesQuery()));
    }
}
