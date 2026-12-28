using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Interfaces;

public interface IBusinessTypeRepository
{
    Task<IReadOnlyList<BusinessType>> GetAllAsync(CancellationToken cancellationToken = default);
}
