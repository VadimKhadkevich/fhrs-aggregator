using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.BusinessTypes;

public sealed record GetBusinessTypesQuery : IQuery<IReadOnlyList<BusinessType>>;

public sealed class GetBusinessTypesQueryHandler(IBusinessTypeRepository repository)
    : IQueryHandler<GetBusinessTypesQuery, IReadOnlyList<BusinessType>>
{
    public Task<IReadOnlyList<BusinessType>> HandleAsync(
        GetBusinessTypesQuery query,
        CancellationToken cancellationToken = default) =>
        repository.GetAllAsync(cancellationToken);
}
