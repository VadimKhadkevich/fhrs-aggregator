using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Infrastructure.Persistence.Repositories;

public sealed class MongoLocalAuthorityRepository(MongoDbContext context) : ILocalAuthorityRepository
{
    private readonly MongoDbContext _context = context;

    public Task<IReadOnlyList<LocalAuthority>> GetAllAsync(CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("Local authority lookup will be implemented in a dedicated feature PR.");

    public Task<LocalAuthority?> GetByIdAsync(int localAuthorityId, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("Local authority lookup will be implemented in a dedicated feature PR.");

    public Task UpsertManyAsync(IEnumerable<LocalAuthority> authorities, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("Local authority sync persistence will be implemented in a dedicated feature PR.");
}
