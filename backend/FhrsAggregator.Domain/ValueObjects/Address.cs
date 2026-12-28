namespace FhrsAggregator.Domain.ValueObjects;

public sealed record Address(
    string AddressLine1,
    string AddressLine2,
    string AddressLine3,
    string AddressLine4,
    string PostCode)
{
    public string ToFormattedString()
    {
        var parts = new[] { AddressLine1, AddressLine2, AddressLine3, AddressLine4, PostCode }
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim());

        return string.Join(", ", parts);
    }
}
