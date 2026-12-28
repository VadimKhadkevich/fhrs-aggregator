using FhrsAggregator.Domain.Enums;

namespace FhrsAggregator.Domain.Entities;

public sealed class LocalAuthority
{
    public int LocalAuthorityId { get; init; }
    public string LocalAuthorityIdCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string FriendlyName { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string RegionName { get; init; } = string.Empty;
    public string OpenDataFileUrl { get; init; } = string.Empty;
    public int EstablishmentCount { get; init; }
    public SchemeType SchemeType { get; init; } = SchemeType.Unknown;
    public DateTime? LastPublishedDate { get; init; }
}
