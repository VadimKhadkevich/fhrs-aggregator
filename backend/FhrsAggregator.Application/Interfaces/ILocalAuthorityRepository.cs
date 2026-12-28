using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Interfaces;

public interface ILocalAuthorityRepository
{
    Task<IReadOnlyList<Authority>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Authority?> GetByIdAsync(int localAuthorityId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Authority>> GetByCountryIdAsync(int countryId, CancellationToken cancellationToken = default);
    Task UpsertManyAsync(IEnumerable<Authority> authorities, CancellationToken cancellationToken = default);
}
