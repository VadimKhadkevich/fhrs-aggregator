using FhrsAggregator.Domain.Enums;
using FhrsAggregator.Domain.ValueObjects;

namespace FhrsAggregator.Domain.Entities;

public sealed class Establishment
{
    public int FhrsId { get; init; }
    public string LocalAuthorityBusinessId { get; init; } = string.Empty;
    public string BusinessName { get; init; } = string.Empty;
    public string BusinessType { get; init; } = string.Empty;
    public int BusinessTypeId { get; init; }
    public Address Address { get; init; } = new(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
    public string Phone { get; init; } = string.Empty;
    public string RatingValue { get; init; } = string.Empty;
    public string RatingKey { get; init; } = string.Empty;
    public DateTime? RatingDate { get; init; }
    public string LocalAuthorityCode { get; init; } = string.Empty;
    public string LocalAuthorityName { get; init; } = string.Empty;
    public string LocalAuthorityWebSite { get; init; } = string.Empty;
    public string LocalAuthorityEmailAddress { get; init; } = string.Empty;
    public InspectionScores? Scores { get; init; }
    public SchemeType SchemeType { get; init; } = SchemeType.Unknown;
    public GeoLocation? Geocode { get; init; }
    public string RightToReply { get; init; } = string.Empty;
    public bool NewRatingPending { get; init; }
    public DateTime LastSyncedAtUtc { get; init; }

    public int? TryGetNumericRating() =>
        int.TryParse(RatingValue, out var rating) && rating is >= 0 and <= 5
            ? rating
            : null;

    public bool IsAwaitingInspection() =>
        string.Equals(RatingValue, "AwaitingInspection", StringComparison.OrdinalIgnoreCase)
        || string.Equals(RatingValue, "Awaiting Inspection", StringComparison.OrdinalIgnoreCase);
}
