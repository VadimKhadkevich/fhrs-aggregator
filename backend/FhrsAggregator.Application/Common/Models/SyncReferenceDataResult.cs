namespace FhrsAggregator.Application.Common.Models;

public sealed record SyncReferenceDataResult(
    int Countries,
    int Regions,
    int Authorities,
    int BusinessTypes,
    int ScoreDescriptors);
