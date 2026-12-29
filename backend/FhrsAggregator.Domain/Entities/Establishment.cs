using FhrsAggregator.Domain.ValueObjects;

namespace FhrsAggregator.Domain.Entities;

public sealed class Establishment
{
    public int Id { get; init; }
    public int BusinessTypeId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public string LocalAuthorityCode { get; init; } = string.Empty;
    public string? RatingDate { get; init; }
    public string RatingValue { get; init; } = string.Empty;
    public string SchemeType { get; init; } = string.Empty;
    public InspectionScores? Scores { get; init; }

    public static string FormatAddress(
        string? addressLine1,
        string? addressLine2,
        string? addressLine3,
        string? addressLine4)
    {
        var parts = new[] { addressLine1, addressLine2, addressLine3, addressLine4 }
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p!.Trim());

        return string.Join(", ", parts);
    }

    public int? TryGetNumericRating() =>
        int.TryParse(RatingValue, out var rating) && rating is >= 0 and <= 5
            ? rating
            : null;

    public bool IsAwaitingInspection() =>
        string.Equals(RatingValue, "AwaitingInspection", StringComparison.OrdinalIgnoreCase)
        || string.Equals(RatingValue, "Awaiting Inspection", StringComparison.OrdinalIgnoreCase);
}
