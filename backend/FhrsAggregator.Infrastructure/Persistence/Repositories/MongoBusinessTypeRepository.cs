using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;
using MongoDB.Driver;

namespace FhrsAggregator.Infrastructure.Persistence.Repositories;

public sealed class MongoBusinessTypeRepository(MongoDbContext context) : IBusinessTypeRepository
{
    public async Task<IReadOnlyList<BusinessType>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.BusinessTypes
            .Find(Builders<BusinessType>.Filter.Empty)
            .SortBy(x => x.Id)
            .ToListAsync(cancellationToken);
}
