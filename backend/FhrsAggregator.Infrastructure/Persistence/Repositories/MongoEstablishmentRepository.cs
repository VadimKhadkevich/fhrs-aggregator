using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Infrastructure.Persistence.Repositories;

public sealed class MongoEstablishmentRepository(MongoDbContext context) : IEstablishmentRepository
{
    private readonly MongoDbContext _context = context;

    public Task<Establishment?> GetByFhrsIdAsync(int fhrsId, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("Establishment lookup will be implemented in a dedicated feature PR.");

    public Task<PagedResult<Establishment>> SearchAsync(EstablishmentFilter filter, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("Establishment search will be implemented in a dedicated feature PR.");

    public Task UpsertManyAsync(IEnumerable<Establishment> establishments, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("Establishment sync persistence will be implemented in a dedicated feature PR.");
}
