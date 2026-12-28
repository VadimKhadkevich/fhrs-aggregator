namespace FhrsAggregator.Infrastructure.Persistence;

public sealed class MongoDbOptions
{
    public const string SectionName = "MongoDb";

    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = "fhrs_aggregator";
    public string EstablishmentsCollectionName { get; set; } = "establishments";
    public string LocalAuthoritiesCollectionName { get; set; } = "local_authorities";
}
