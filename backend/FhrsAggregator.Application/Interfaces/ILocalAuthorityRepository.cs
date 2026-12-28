using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Interfaces;

public interface ILocalAuthorityRepository
{
    Task<IReadOnlyList<LocalAuthority>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LocalAuthority?> GetByIdAsync(int localAuthorityId, CancellationToken cancellationToken = default);
    Task UpsertManyAsync(IEnumerable<LocalAuthority> authorities, CancellationToken cancellationToken = default);
}
