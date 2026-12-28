using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Countries;

public sealed record GetCountriesQuery : IQuery<IReadOnlyList<Country>>;

public sealed class GetCountriesQueryHandler(ICountryRepository repository)
    : IQueryHandler<GetCountriesQuery, IReadOnlyList<Country>>
{
    public Task<IReadOnlyList<Country>> HandleAsync(
        GetCountriesQuery query,
        CancellationToken cancellationToken = default) =>
        repository.GetAllAsync(cancellationToken);
}
