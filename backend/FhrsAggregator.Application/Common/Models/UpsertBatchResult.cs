namespace FhrsAggregator.Application.Common.Models;

public sealed record UpsertBatchResult(int Inserted, int Updated, int Unchanged);
