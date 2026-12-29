using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Interfaces;

public interface IFhrsApiClient
{
    Task<IReadOnlyList<Country>> GetCountriesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Region>> GetRegionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Authority>> GetAuthoritiesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BusinessType>> GetBusinessTypesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScoreDescriptor>> GetScoreDescriptorsAsync(CancellationToken cancellationToken = default);
    Task<Establishment?> GetEstablishmentByIdAsync(int fhrsId, CancellationToken cancellationToken = default);
}
