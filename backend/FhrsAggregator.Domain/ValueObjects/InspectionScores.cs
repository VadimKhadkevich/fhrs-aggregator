namespace FhrsAggregator.Domain.ValueObjects;

public sealed record InspectionScores(
    int? Hygiene,
    int? Structural,
    int? ConfidenceInManagement);
