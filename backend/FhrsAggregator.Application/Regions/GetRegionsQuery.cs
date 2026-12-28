using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Regions;

public sealed record GetRegionsQuery : IQuery<IReadOnlyList<Region>>;

public sealed class GetRegionsQueryHandler(IRegionRepository repository)
    : IQueryHandler<GetRegionsQuery, IReadOnlyList<Region>>
{
    public Task<IReadOnlyList<Region>> HandleAsync(
        GetRegionsQuery query,
        CancellationToken cancellationToken = default) =>
        repository.GetAllAsync(cancellationToken);
}
