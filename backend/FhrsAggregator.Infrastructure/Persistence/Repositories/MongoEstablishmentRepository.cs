using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;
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

    public Task UpsertManyAsync(IEnumerable<Establishment> establishments, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("Establishment sync persistence will be implemented in a dedicated feature PR.");
}
