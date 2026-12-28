namespace FhrsAggregator.Domain.Entities;

public sealed class Authority
{
    public int Id { get; init; }
    public string AuthorityName { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int EstablishmentCount { get; init; }
    public string LocalAuthorityCode { get; init; } = string.Empty;
    public int? CountryId { get; init; }
}
