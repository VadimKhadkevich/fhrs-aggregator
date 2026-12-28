using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.ScoreDescriptors;

/// <summary>Returns null when the establishment does not exist.</summary>
public sealed record GetScoreDescriptorsByEstablishmentIdQuery(int EstablishmentId)
    : IQuery<IReadOnlyList<ScoreDescriptor>?>;

public sealed class GetScoreDescriptorsByEstablishmentIdQueryHandler(
    IEstablishmentRepository establishments,
    IScoreDescriptorRepository scoreDescriptors)
    : IQueryHandler<GetScoreDescriptorsByEstablishmentIdQuery, IReadOnlyList<ScoreDescriptor>?>
{
    public async Task<IReadOnlyList<ScoreDescriptor>?> HandleAsync(
        GetScoreDescriptorsByEstablishmentIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var establishment = await establishments.GetByFhrsIdAsync(query.EstablishmentId, cancellationToken);
        if (establishment is null)
        {
            return null;
        }

        return establishment.Scores is null
            ? []
            : await scoreDescriptors.GetByScoresAsync(establishment.Scores, cancellationToken);
    }
}
