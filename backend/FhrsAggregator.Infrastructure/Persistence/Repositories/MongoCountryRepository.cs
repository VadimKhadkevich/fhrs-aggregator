using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;
using MongoDB.Driver;

namespace FhrsAggregator.Infrastructure.Persistence.Repositories;

public sealed class MongoCountryRepository(MongoDbContext context) : ICountryRepository
{
    public async Task<IReadOnlyList<Country>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.Countries
            .Find(Builders<Country>.Filter.Empty)
            .SortBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public Task UpsertManyAsync(IEnumerable<Country> countries, CancellationToken cancellationToken = default) =>
        MongoBulkUpsert.UpsertManyAsync(context.Countries, countries, x => x.Id, x => x.Id, cancellationToken);
}
