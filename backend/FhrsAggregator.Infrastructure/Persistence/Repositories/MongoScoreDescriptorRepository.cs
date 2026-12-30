using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.ValueObjects;
using MongoDB.Driver;

namespace FhrsAggregator.Infrastructure.Persistence.Repositories;

public sealed class MongoScoreDescriptorRepository(MongoDbContext context) : IScoreDescriptorRepository
{
    public async Task<IReadOnlyList<ScoreDescriptor>> GetByScoresAsync(
        InspectionScores scores,
        CancellationToken cancellationToken = default)
    {
        // Category names as published by the FHRS API.
        var filters = new (string Category, int? Score)[]
            {
                ("Hygiene", scores.Hygiene),
                ("Structural", scores.Structural),
                ("Confidence", scores.ConfidenceInManagement)
            }
            .Where(x => x.Score.HasValue)
            .Select(x => Builders<ScoreDescriptor>.Filter.Where(
                d => d.ScoreCategory == x.Category && d.Score == x.Score!.Value))
            .ToList();

        if (filters.Count == 0)
        {
            return [];
        }

        return await context.ScoreDescriptors
            .Find(Builders<ScoreDescriptor>.Filter.Or(filters))
            .SortBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public Task UpsertManyAsync(IEnumerable<ScoreDescriptor> scoreDescriptors, CancellationToken cancellationToken = default) =>
        MongoBulkUpsert.UpsertManyAsync(context.ScoreDescriptors, scoreDescriptors, x => x.Id, x => x.Id, cancellationToken);
}
