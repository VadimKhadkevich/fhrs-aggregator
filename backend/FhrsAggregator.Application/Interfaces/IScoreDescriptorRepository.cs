using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.ValueObjects;

namespace FhrsAggregator.Application.Interfaces;

public interface IScoreDescriptorRepository
{
    Task<IReadOnlyList<ScoreDescriptor>> GetByScoresAsync(
        InspectionScores scores,
        CancellationToken cancellationToken = default);
}
