namespace FhrsAggregator.Application.Common.Models;

public sealed record PopulateEstablishmentsResult(
    int TotalRowsRead,
    int Inserted,
    int Updated,
    int Unchanged,
    int SkippedNonFhrs,
    int SkippedInvalid);
