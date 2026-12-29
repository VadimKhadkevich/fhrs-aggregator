using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Interfaces;

public interface IEstablishmentRepository
{
    Task<Establishment?> GetByFhrsIdAsync(int fhrsId, CancellationToken cancellationToken = default);
    Task<PagedResult<Establishment>> SearchAsync(EstablishmentFilter filter, CancellationToken cancellationToken = default);
    Task<UpsertBatchResult> UpsertManyAsync(IEnumerable<Establishment> establishments, CancellationToken cancellationToken = default);
}
