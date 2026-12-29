using System.Net.Http.Json;
using System.Text.Json;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.Enums;

namespace FhrsAggregator.Infrastructure.ExternalApis;

public sealed class FhrsApiClient(HttpClient httpClient) : IFhrsApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient = httpClient;

    public async Task<IReadOnlyList<Country>> GetCountriesAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetFromJsonAsync<CountriesEnvelope>("Countries", JsonOptions, cancellationToken);
        return (response?.Countries ?? [])
            .Select(c => new Country { Id = c.Id, Name = c.Name ?? string.Empty })
            .ToList();
    }

    public async Task<IReadOnlyList<Region>> GetRegionsAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetFromJsonAsync<RegionsEnvelope>("Regions", JsonOptions, cancellationToken);
        return (response?.Regions ?? [])
            .Select(r => new Region { Id = r.Id, Name = r.Name ?? string.Empty })
            .ToList();
    }

    public async Task<IReadOnlyList<Authority>> GetAuthoritiesAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetFromJsonAsync<AuthoritiesEnvelope>("Authorities", JsonOptions, cancellationToken);
        return (response?.Authorities ?? [])
            .Select(a =>
            {
                var name = a.Name ?? string.Empty;
                return new Authority
                {
                    Id = a.LocalAuthorityId,
                    AuthorityName = name,
                    Name = name,
                    EstablishmentCount = a.EstablishmentCount,
                    LocalAuthorityCode = a.LocalAuthorityIdCode ?? string.Empty,
                    CountryId = ResolveCountryId(a.RegionName, a.SchemeType)
                };
            })
            .ToList();
    }

    public async Task<IReadOnlyList<BusinessType>> GetBusinessTypesAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetFromJsonAsync<BusinessTypesEnvelope>("BusinessTypes", JsonOptions, cancellationToken);
        return (response?.BusinessTypes ?? [])
            .Where(b => b.BusinessTypeId > 0)
            .Select(b => new BusinessType { Id = b.BusinessTypeId, Name = b.BusinessTypeName ?? string.Empty })
            .ToList();
    }

    public async Task<IReadOnlyList<ScoreDescriptor>> GetScoreDescriptorsAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetFromJsonAsync<ScoreDescriptorsEnvelope>("ScoreDescriptors", JsonOptions, cancellationToken);
        return (response?.ScoreDescriptors ?? [])
            .Select(s => new ScoreDescriptor
            {
                Id = s.Id,
                ScoreCategory = s.ScoreCategory ?? string.Empty,
                Score = s.Score,
                Description = s.Description ?? string.Empty
            })
            .ToList();
    }

    public Task<Establishment?> GetEstablishmentByIdAsync(int fhrsId, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("FHRS API client will be implemented in a dedicated feature PR.");

    // FHRS API authorities expose RegionName rather than CountryId; Scotland/Wales/NI match country names,
    // and the remaining 9 regions belong to England (1).
    internal static int? ResolveCountryId(string? regionName, int schemeType)
    {
        if (schemeType == (int)SchemeType.Fhis
            || string.Equals(regionName, "Scotland", StringComparison.OrdinalIgnoreCase))
        {
            return 3;
        }

        if (string.Equals(regionName, "Northern Ireland", StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }

        if (string.Equals(regionName, "Wales", StringComparison.OrdinalIgnoreCase))
        {
            return 4;
        }

        return string.IsNullOrWhiteSpace(regionName) ? null : 1;
    }

    private sealed record CountriesEnvelope(List<CountryDto>? Countries);
    private sealed record CountryDto(int Id, string? Name);

    private sealed record RegionsEnvelope(List<RegionDto>? Regions);
    private sealed record RegionDto(int Id, string? Name);

    private sealed record AuthoritiesEnvelope(List<AuthorityDto>? Authorities);
    private sealed record AuthorityDto(
        int LocalAuthorityId,
        string? LocalAuthorityIdCode,
        string? Name,
        string? RegionName,
        int EstablishmentCount,
        int SchemeType);

    private sealed record BusinessTypesEnvelope(List<BusinessTypeDto>? BusinessTypes);
    private sealed record BusinessTypeDto(int BusinessTypeId, string? BusinessTypeName);

    private sealed record ScoreDescriptorsEnvelope(List<ScoreDescriptorDto>? ScoreDescriptors);
    private sealed record ScoreDescriptorDto(int Id, string? ScoreCategory, int Score, string? Description);
}
