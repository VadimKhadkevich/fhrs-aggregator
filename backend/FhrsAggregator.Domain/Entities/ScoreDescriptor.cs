namespace FhrsAggregator.Domain.Entities;

public sealed class ScoreDescriptor
{
    public int Id { get; init; }
    public string ScoreCategory { get; init; } = string.Empty;
    public int Score { get; init; }
    public string Description { get; init; } = string.Empty;
}
