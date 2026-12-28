using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;
using MongoDB.Driver;

namespace FhrsAggregator.Infrastructure.Persistence.Repositories;

public sealed class MongoLocalAuthorityRepository(MongoDbContext context) : ILocalAuthorityRepository
{
    private readonly MongoDbContext _context = context;

    public async Task<IReadOnlyList<Authority>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _context.Authorities
            .Find(Builders<Authority>.Filter.Empty)
            .SortBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<Authority?> GetByIdAsync(int localAuthorityId, CancellationToken cancellationToken = default) =>
        await _context.Authorities
            .Find(x => x.Id == localAuthorityId)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Authority>> GetByCountryIdAsync(int countryId, CancellationToken cancellationToken = default) =>
        await _context.Authorities
            .Find(x => x.CountryId == countryId)
            .ToListAsync(cancellationToken);

    public Task UpsertManyAsync(IEnumerable<Authority> authorities, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("Local authority sync persistence will be implemented in a dedicated feature PR.");
}
