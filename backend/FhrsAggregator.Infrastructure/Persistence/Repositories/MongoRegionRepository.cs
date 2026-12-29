using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;
using MongoDB.Driver;

namespace FhrsAggregator.Infrastructure.Persistence.Repositories;

public sealed class MongoRegionRepository(MongoDbContext context) : IRegionRepository
{
    public async Task<IReadOnlyList<Region>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.Regions
            .Find(Builders<Region>.Filter.Empty)
            .SortBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public Task UpsertManyAsync(IEnumerable<Region> regions, CancellationToken cancellationToken = default) =>
        MongoBulkUpsert.UpsertManyAsync(context.Regions, regions, x => x.Id, x => x.Id, cancellationToken);
}
