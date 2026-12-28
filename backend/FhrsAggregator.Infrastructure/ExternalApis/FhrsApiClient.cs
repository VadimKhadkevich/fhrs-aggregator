using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Infrastructure.ExternalApis;

public sealed class FhrsApiClient(HttpClient httpClient) : IFhrsApiClient
{
    private readonly HttpClient _httpClient = httpClient;

    public Task<IReadOnlyList<LocalAuthority>> GetAuthoritiesAsync(CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("FHRS API client will be implemented in a dedicated feature PR.");

    public Task<Establishment?> GetEstablishmentByIdAsync(int fhrsId, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("FHRS API client will be implemented in a dedicated feature PR.");
}
