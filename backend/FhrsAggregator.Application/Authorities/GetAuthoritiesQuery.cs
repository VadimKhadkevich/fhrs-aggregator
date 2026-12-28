using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Authorities;

public sealed record GetAuthoritiesQuery : IQuery<IReadOnlyList<Authority>>;

public sealed class GetAuthoritiesQueryHandler(ILocalAuthorityRepository repository)
    : IQueryHandler<GetAuthoritiesQuery, IReadOnlyList<Authority>>
{
    public Task<IReadOnlyList<Authority>> HandleAsync(
        GetAuthoritiesQuery query,
        CancellationToken cancellationToken = default) =>
        repository.GetAllAsync(cancellationToken);
}
