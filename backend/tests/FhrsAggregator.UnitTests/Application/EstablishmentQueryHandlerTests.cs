using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Establishments;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Application.ScoreDescriptors;
using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.ValueObjects;
using NSubstitute;

namespace FhrsAggregator.UnitTests.Application;

public sealed class EstablishmentQueryHandlerTests
{
    private static readonly Authority Aberdeen = new() { Id = 197, LocalAuthorityCode = "760", CountryId = 3 };

    private readonly IEstablishmentRepository _establishments = Substitute.For<IEstablishmentRepository>();
    private readonly ILocalAuthorityRepository _authorities = Substitute.For<ILocalAuthorityRepository>();
    private readonly IScoreDescriptorRepository _descriptors = Substitute.For<IScoreDescriptorRepository>();
    private readonly PagedResult<Establishment> _page = new([new Establishment { Id = 1 }], 1, 1, 20);
    private EstablishmentFilter? _filter;

    public EstablishmentQueryHandlerTests()
    {
        _establishments
            .SearchAsync(Arg.Do<EstablishmentFilter>(f => _filter = f), Arg.Any<CancellationToken>())
            .Returns(_page);
        _authorities.GetByIdAsync(197, Arg.Any<CancellationToken>()).Returns(Aberdeen);
        _authorities.GetByCountryIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns([]);
    }

    private Task<PagedResult<Establishment>> Search(GetEstablishmentsQuery query) =>
        new GetEstablishmentsQueryHandler(_establishments, _authorities).HandleAsync(query);

    [Fact]
    public async Task Search_WithoutAuthorityFilters_PassesPagingAndBusinessType()
    {
        var result = await Search(new GetEstablishmentsQuery(2, 50, BusinessTypeId: 7));

        Assert.Same(_page, result);
        Assert.Equal(new EstablishmentFilter { PageNumber = 2, PageSize = 50, BusinessTypeId = 7 }, _filter);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(3)]
    public async Task Search_ByAuthority_FiltersByItsCode(int? countryId)
    {
        await Search(new GetEstablishmentsQuery(1, 20, countryId, 197));

        Assert.Equal(["760"], _filter!.LocalAuthorityCodes!);
    }

    [Fact]
    public async Task Search_ByCountry_FiltersByAllItsAuthorityCodes()
    {
        _authorities.GetByCountryIdAsync(3, Arg.Any<CancellationToken>())
            .Returns([Aberdeen, new Authority { Id = 198, LocalAuthorityCode = "761", CountryId = 3 }]);

        await Search(new GetEstablishmentsQuery(1, 20, CountryId: 3));

        Assert.Equal(["760", "761"], _filter!.LocalAuthorityCodes!);
    }

    [Theory]
    [InlineData(null, 999)]
    [InlineData(1, 197)]
    [InlineData(77, null)]
    public async Task Search_WhenNoAuthorityMatches_ReturnsEmptyPageWithoutSearching(int? countryId, int? authorityId)
    {
        var result = await Search(new GetEstablishmentsQuery(4, 30, countryId, authorityId));

        Assert.Empty(result.Items);
        Assert.Equal((0, 4, 30), (result.TotalCount, result.PageNumber, result.PageSize));
        Assert.Null(_filter);
    }

    [Fact]
    public async Task GetById_ReturnsEstablishmentOrNull()
    {
        var expected = new Establishment { Id = 414671 };
        _establishments.GetByFhrsIdAsync(414671, Arg.Any<CancellationToken>()).Returns(expected);
        _establishments.GetByFhrsIdAsync(2, Arg.Any<CancellationToken>()).Returns((Establishment?)null);
        var handler = new GetEstablishmentByIdQueryHandler(_establishments);

        Assert.Same(expected, await handler.HandleAsync(new GetEstablishmentByIdQuery(414671)));
        Assert.Null(await handler.HandleAsync(new GetEstablishmentByIdQuery(2)));
    }

    private Task<IReadOnlyList<ScoreDescriptor>?> GetDescriptors(Establishment? establishment)
    {
        _establishments.GetByFhrsIdAsync(1, Arg.Any<CancellationToken>()).Returns(establishment);
        return new GetScoreDescriptorsByEstablishmentIdQueryHandler(_establishments, _descriptors)
            .HandleAsync(new GetScoreDescriptorsByEstablishmentIdQuery(1));
    }

    [Fact]
    public async Task ScoreDescriptors_UnknownEstablishment_ReturnsNull() =>
        Assert.Null(await GetDescriptors(null));

    [Fact]
    public async Task ScoreDescriptors_EstablishmentWithoutScores_ReturnsEmpty() =>
        Assert.Empty((await GetDescriptors(new Establishment { Id = 1 }))!);

    [Fact]
    public async Task ScoreDescriptors_LooksUpEstablishmentScores()
    {
        var scores = new InspectionScores(5, 10, 0);
        ScoreDescriptor[] expected = [new() { Id = 7 }];
        _descriptors.GetByScoresAsync(scores, Arg.Any<CancellationToken>()).Returns(expected);

        Assert.Same(expected, await GetDescriptors(new Establishment { Id = 1, Scores = scores }));
    }
}
