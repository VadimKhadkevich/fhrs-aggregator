using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Interfaces;

public interface IRegionRepository
{
    Task<IReadOnlyList<Region>> GetAllAsync(CancellationToken cancellationToken = default);
    Task UpsertManyAsync(IEnumerable<Region> regions, CancellationToken cancellationToken = default);
}
