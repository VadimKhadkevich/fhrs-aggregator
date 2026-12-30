using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Interfaces;

public interface ICountryRepository
{
    Task<IReadOnlyList<Country>> GetAllAsync(CancellationToken cancellationToken = default);
    Task UpsertManyAsync(IEnumerable<Country> countries, CancellationToken cancellationToken = default);
}
