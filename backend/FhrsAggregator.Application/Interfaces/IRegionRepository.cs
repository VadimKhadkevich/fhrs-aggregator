using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Interfaces;

public interface IRegionRepository
{
    Task<IReadOnlyList<Region>> GetAllAsync(CancellationToken cancellationToken = default);
}
