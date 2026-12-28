using FhrsAggregator.Domain.Entities;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace FhrsAggregator.Infrastructure.Persistence;

public sealed class MongoDbContext
{
    private readonly MongoDbOptions _options;

    public MongoDbContext(IMongoClient client, IOptions<MongoDbOptions> options)
    {
        _options = options.Value;
        Database = client.GetDatabase(_options.DatabaseName);
    }

    public IMongoDatabase Database { get; }

    public IMongoCollection<Establishment> Establishments =>
        Database.GetCollection<Establishment>(_options.EstablishmentsCollectionName);

    public IMongoCollection<LocalAuthority> LocalAuthorities =>
        Database.GetCollection<LocalAuthority>(_options.LocalAuthoritiesCollectionName);
}
