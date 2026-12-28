using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Interfaces;

public interface IFhrsApiClient
{
    Task<IReadOnlyList<Authority>> GetAuthoritiesAsync(CancellationToken cancellationToken = default);
    Task<Establishment?> GetEstablishmentByIdAsync(int fhrsId, CancellationToken cancellationToken = default);
}
