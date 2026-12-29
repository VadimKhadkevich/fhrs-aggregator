using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Driver;

namespace FhrsAggregator.Infrastructure.Persistence.Repositories;

public sealed class MongoEstablishmentRepository(MongoDbContext context) : IEstablishmentRepository
{
    private readonly MongoDbContext _context = context;

    public async Task<Establishment?> GetByFhrsIdAsync(int fhrsId, CancellationToken cancellationToken = default) =>
        await _context.Establishments
            .Find(x => x.Id == fhrsId)
            .FirstOrDefaultAsync(cancellationToken);

    // Only BusinessTypeId, LocalAuthorityCodes and paging are supported so far.
    public async Task<PagedResult<Establishment>> SearchAsync(EstablishmentFilter filter, CancellationToken cancellationToken = default)
    {
        var builder = Builders<Establishment>.Filter;
        var criteria = builder.Empty;

        if (filter.BusinessTypeId is { } businessTypeId)
        {
            criteria &= builder.Eq(x => x.BusinessTypeId, businessTypeId);
        }

        if (filter.LocalAuthorityCodes is { } codes)
        {
            criteria &= builder.In(x => x.LocalAuthorityCode, codes);
        }

        var totalCount = await _context.Establishments
            .CountDocumentsAsync(criteria, cancellationToken: cancellationToken);
        var items = await _context.Establishments
            .Find(criteria)
            .SortBy(x => x.Id)
            .Skip(checked((filter.PageNumber - 1) * filter.PageSize))
            .Limit(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Establishment>(items, checked((int)totalCount), filter.PageNumber, filter.PageSize);
    }

    public async Task<UpsertBatchResult> UpsertManyAsync(
        IEnumerable<Establishment> establishments,
        CancellationToken cancellationToken = default)
    {
        var byId = new Dictionary<int, Establishment>();
        foreach (var establishment in establishments)
        {
            byId[establishment.Id] = establishment;
        }

        if (byId.Count == 0)
        {
            return new UpsertBatchResult(0, 0, 0);
        }

        var ids = byId.Keys.ToList();
        var existingFilter = Builders<Establishment>.Filter.In(x => x.Id, ids);
        var projection = Builders<Establishment>.Projection
            .Include(x => x.Id)
            .Include(x => x.RatingDate);

        var existingDocs = await _context.Establishments
            .Find(existingFilter)
            .Project<BsonDocument>(projection)
            .ToListAsync(cancellationToken);

        var existingRatingDates = new Dictionary<int, string?>(existingDocs.Count);
        foreach (var doc in existingDocs)
        {
            var id = doc["_id"].AsInt32;
            string? ratingDate = doc.TryGetValue("ratingDate", out var value) && !value.IsBsonNull
                ? value.AsString
                : null;
            existingRatingDates[id] = ratingDate;
        }

        var writes = new List<WriteModel<Establishment>>();
        var inserted = 0;
        var updated = 0;
        var unchanged = 0;

        foreach (var establishment in byId.Values)
        {
            if (existingRatingDates.TryGetValue(establishment.Id, out var existingRatingDate))
            {
                if (string.Equals(existingRatingDate, establishment.RatingDate, StringComparison.Ordinal))
                {
                    unchanged++;
                    continue;
                }

                updated++;
            }
            else
            {
                inserted++;
            }

            var idFilter = Builders<Establishment>.Filter.Eq(x => x.Id, establishment.Id);
            writes.Add(new ReplaceOneModel<Establishment>(idFilter, establishment) { IsUpsert = true });
        }

        if (writes.Count > 0)
        {
            await _context.Establishments.BulkWriteAsync(
                writes,
                new BulkWriteOptions { IsOrdered = false },
                cancellationToken);
        }

        return new UpsertBatchResult(inserted, updated, unchanged);
    }
}
