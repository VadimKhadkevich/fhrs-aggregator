using System.Linq.Expressions;
using MongoDB.Driver;

namespace FhrsAggregator.Infrastructure.Persistence.Repositories;

internal static class MongoBulkUpsert
{
    public static async Task UpsertManyAsync<TEntity>(
        IMongoCollection<TEntity> collection,
        IEnumerable<TEntity> entities,
        Func<TEntity, int> getId,
        Expression<Func<TEntity, int>> idSelector,
        CancellationToken cancellationToken)
    {
        var byId = new Dictionary<int, TEntity>();
        foreach (var entity in entities)
        {
            byId[getId(entity)] = entity;
        }

        if (byId.Count == 0)
        {
            return;
        }

        var writes = byId.Values
            .Select(entity => (WriteModel<TEntity>)new ReplaceOneModel<TEntity>(
                Builders<TEntity>.Filter.Eq(idSelector, getId(entity)),
                entity)
            {
                IsUpsert = true
            })
            .ToList();

        await collection.BulkWriteAsync(
            writes,
            new BulkWriteOptions { IsOrdered = false },
            cancellationToken);
    }
}
