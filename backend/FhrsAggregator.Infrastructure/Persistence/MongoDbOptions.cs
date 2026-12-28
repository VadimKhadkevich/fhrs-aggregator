namespace FhrsAggregator.Infrastructure.Persistence;

public sealed class MongoDbOptions
{
    public const string SectionName = "MongoDb";

    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = "fhrs-data";
    public string AuthoritiesCollectionName { get; set; } = "authorities";
    public string BusinessTypesCollectionName { get; set; } = "businessTypes";
    public string CountriesCollectionName { get; set; } = "countries";
    public string EstablishmentsCollectionName { get; set; } = "establishments";
    public string RegionsCollectionName { get; set; } = "regions";
    public string ScoreDescriptorsCollectionName { get; set; } = "scoreDescriptors";
}
