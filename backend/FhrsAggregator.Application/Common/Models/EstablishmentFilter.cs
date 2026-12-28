using FhrsAggregator.Domain.Enums;

namespace FhrsAggregator.Application.Common.Models;

public sealed record EstablishmentFilter
{
    public string? Name { get; init; }
    public string? Address { get; init; }
    public string? PostCode { get; init; }
    public int? BusinessTypeId { get; init; }
    public IReadOnlyCollection<string>? LocalAuthorityCodes { get; init; }
    public SchemeType? SchemeType { get; init; }
    public string? RatingValue { get; init; }
    public string? RatingOperator { get; init; }
    public decimal? Latitude { get; init; }
    public decimal? Longitude { get; init; }
    public int? MaxDistanceMiles { get; init; }
    public string? SortBy { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
