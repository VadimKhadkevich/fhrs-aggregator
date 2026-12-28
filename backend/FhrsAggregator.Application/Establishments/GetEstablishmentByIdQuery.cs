using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Establishments;

public sealed record GetEstablishmentByIdQuery(int Id) : IQuery<Establishment?>;

public sealed class GetEstablishmentByIdQueryHandler(IEstablishmentRepository repository)
    : IQueryHandler<GetEstablishmentByIdQuery, Establishment?>
{
    public Task<Establishment?> HandleAsync(
        GetEstablishmentByIdQuery query,
        CancellationToken cancellationToken = default) =>
        repository.GetByFhrsIdAsync(query.Id, cancellationToken);
}
