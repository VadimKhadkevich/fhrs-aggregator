using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Application.ReferenceData;
using FhrsAggregator.Domain.Entities;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace FhrsAggregator.UnitTests.Application;

public sealed class SyncReferenceDataCommandHandlerTests
{
    private readonly IFhrsApiClient _fhrsApiClient = Substitute.For<IFhrsApiClient>();
    private readonly ICountryRepository _countries = Substitute.For<ICountryRepository>();
    private readonly IRegionRepository _regions = Substitute.For<IRegionRepository>();
    private readonly ILocalAuthorityRepository _authorities = Substitute.For<ILocalAuthorityRepository>();
    private readonly IBusinessTypeRepository _businessTypes = Substitute.For<IBusinessTypeRepository>();
    private readonly IScoreDescriptorRepository _scoreDescriptors = Substitute.For<IScoreDescriptorRepository>();

    private SyncReferenceDataCommandHandler CreateHandler() => new(
        _fhrsApiClient,
        _countries,
        _regions,
        _authorities,
        _businessTypes,
        _scoreDescriptors);

    [Fact]
    public async Task HandleAsync_FetchesAndUpsertsAllReferenceDataAndReturnsCounts()
    {
        IReadOnlyList<Country> countries = [new Country { Id = 1, Name = "England" }, new Country { Id = 3, Name = "Scotland" }];
        IReadOnlyList<Region> regions = [new Region { Id = 3, Name = "London" }];
        IReadOnlyList<Authority> authorities =
        [
            new Authority { Id = 197, Name = "Aberdeen City", AuthorityName = "Aberdeen City", LocalAuthorityCode = "760", CountryId = 3 }
        ];
        IReadOnlyList<BusinessType> businessTypes =
        [
            new BusinessType { Id = 1, Name = "Restaurant/Cafe/Canteen" },
            new BusinessType { Id = 7843, Name = "Pub/bar/nightclub" },
            new BusinessType { Id = 7844, Name = "Takeaway/sandwich shop" }
        ];
        IReadOnlyList<ScoreDescriptor> scoreDescriptors =
        [
            new ScoreDescriptor { Id = 7, ScoreCategory = "Hygiene", Score = 5, Description = "Good" }
        ];

        _fhrsApiClient.GetCountriesAsync(Arg.Any<CancellationToken>()).Returns(countries);
        _fhrsApiClient.GetRegionsAsync(Arg.Any<CancellationToken>()).Returns(regions);
        _fhrsApiClient.GetAuthoritiesAsync(Arg.Any<CancellationToken>()).Returns(authorities);
        _fhrsApiClient.GetBusinessTypesAsync(Arg.Any<CancellationToken>()).Returns(businessTypes);
        _fhrsApiClient.GetScoreDescriptorsAsync(Arg.Any<CancellationToken>()).Returns(scoreDescriptors);

        var result = await CreateHandler().HandleAsync(new SyncReferenceDataCommand());

        Assert.Equal(2, result.Countries);
        Assert.Equal(1, result.Regions);
        Assert.Equal(1, result.Authorities);
        Assert.Equal(3, result.BusinessTypes);
        Assert.Equal(1, result.ScoreDescriptors);

        await _countries.Received(1).UpsertManyAsync(countries, Arg.Any<CancellationToken>());
        await _regions.Received(1).UpsertManyAsync(regions, Arg.Any<CancellationToken>());
        await _authorities.Received(1).UpsertManyAsync(authorities, Arg.Any<CancellationToken>());
        await _businessTypes.Received(1).UpsertManyAsync(businessTypes, Arg.Any<CancellationToken>());
        await _scoreDescriptors.Received(1).UpsertManyAsync(scoreDescriptors, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_UpstreamFailure_PropagatesWithoutWritingToRepositories()
    {
        _fhrsApiClient.GetCountriesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("Upstream down"));
        _fhrsApiClient.GetRegionsAsync(Arg.Any<CancellationToken>()).Returns([]);
        _fhrsApiClient.GetAuthoritiesAsync(Arg.Any<CancellationToken>()).Returns([]);
        _fhrsApiClient.GetBusinessTypesAsync(Arg.Any<CancellationToken>()).Returns([]);
        _fhrsApiClient.GetScoreDescriptorsAsync(Arg.Any<CancellationToken>()).Returns([]);

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateHandler().HandleAsync(new SyncReferenceDataCommand()));

        await _countries.DidNotReceive().UpsertManyAsync(Arg.Any<IEnumerable<Country>>(), Arg.Any<CancellationToken>());
        await _regions.DidNotReceive().UpsertManyAsync(Arg.Any<IEnumerable<Region>>(), Arg.Any<CancellationToken>());
        await _authorities.DidNotReceive().UpsertManyAsync(Arg.Any<IEnumerable<Authority>>(), Arg.Any<CancellationToken>());
        await _businessTypes.DidNotReceive().UpsertManyAsync(Arg.Any<IEnumerable<BusinessType>>(), Arg.Any<CancellationToken>());
        await _scoreDescriptors.DidNotReceive().UpsertManyAsync(Arg.Any<IEnumerable<ScoreDescriptor>>(), Arg.Any<CancellationToken>());
    }
}
