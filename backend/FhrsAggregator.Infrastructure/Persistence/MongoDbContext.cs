using FhrsAggregator.Domain.Entities;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace FhrsAggregator.Infrastructure.Persistence;

public sealed class MongoDbContext
{
    private readonly MongoDbOptions _options;

    public MongoDbContext(IMongoClient client, IOptions<MongoDbOptions> options)
    {
        MongoClassMapConfiguration.Register();
        _options = options.Value;
        Database = client.GetDatabase(_options.DatabaseName);
    }

    public IMongoDatabase Database { get; }

    public IMongoCollection<Authority> Authorities =>
        Database.GetCollection<Authority>(_options.AuthoritiesCollectionName);

    public IMongoCollection<BusinessType> BusinessTypes =>
        Database.GetCollection<BusinessType>(_options.BusinessTypesCollectionName);

    public IMongoCollection<Country> Countries =>
        Database.GetCollection<Country>(_options.CountriesCollectionName);

    public IMongoCollection<Establishment> Establishments =>
        Database.GetCollection<Establishment>(_options.EstablishmentsCollectionName);

    public IMongoCollection<Region> Regions =>
        Database.GetCollection<Region>(_options.RegionsCollectionName);

    public IMongoCollection<ScoreDescriptor> ScoreDescriptors =>
        Database.GetCollection<ScoreDescriptor>(_options.ScoreDescriptorsCollectionName);
}
