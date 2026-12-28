using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.ValueObjects;
using FhrsAggregator.Infrastructure.Persistence;
using FhrsAggregator.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using NSubstitute;

namespace FhrsAggregator.IntegrationTests.Persistence;

/// <summary>Checks the queries the repositories send, using a mocked Mongo driver.</summary>
public sealed class MongoRepositoryTests
{
    private readonly IMongoDatabase _database = Substitute.For<IMongoDatabase>();
    private readonly MongoDbContext _context;
    private BsonDocument? _filter;
    private BsonDocument? _sort;
    private int? _skip;
    private int? _limit;

    public MongoRepositoryTests()
    {
        var client = Substitute.For<IMongoClient>();
        client.GetDatabase("fhrs-data", Arg.Any<MongoDatabaseSettings>()).Returns(_database);
        _context = new MongoDbContext(client, Options.Create(new MongoDbOptions()));
    }

    private IMongoCollection<T> SetUpCollection<T>(string name, params T[] items)
    {
        var args = new RenderArgs<T>(BsonSerializer.LookupSerializer<T>(), BsonSerializer.SerializerRegistry);
        var cursor = Substitute.For<IAsyncCursor<T>>();
        cursor.MoveNextAsync(Arg.Any<CancellationToken>()).Returns(true, false);
        cursor.Current.Returns(items);

        var collection = Substitute.For<IMongoCollection<T>>();
        collection.FindAsync(
                Arg.Any<FilterDefinition<T>>(), Arg.Any<FindOptions<T, T>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var options = call.Arg<FindOptions<T, T>>();
                _filter = call.Arg<FilterDefinition<T>>().Render(args);
                _sort = options.Sort?.Render(args);
                _skip = options.Skip;
                _limit = options.Limit;
                return cursor;
            });
        _database.GetCollection<T>(name, Arg.Any<MongoCollectionSettings>()).Returns(collection);
        return collection;
    }

    private void AssertQuery(string filter, string? sort = null)
    {
        Assert.Equal(BsonDocument.Parse(filter), _filter);
        Assert.Equal(sort is null ? null : BsonDocument.Parse(sort), _sort);
    }

    [Fact]
    public async Task Regions_GetAll_ReturnsEverythingSortedById()
    {
        SetUpCollection("regions", new Region { Id = 1 }, new Region { Id = 2 });

        Assert.Equal(2, (await new MongoRegionRepository(_context).GetAllAsync()).Count);
        AssertQuery("{}", "{ _id: 1 }");
    }

    [Fact]
    public async Task Countries_GetAll_ReturnsEverythingSortedById()
    {
        SetUpCollection("countries", new Country { Id = 1 });

        Assert.Single(await new MongoCountryRepository(_context).GetAllAsync());
        AssertQuery("{}", "{ _id: 1 }");
    }

    [Fact]
    public async Task BusinessTypes_GetAll_ReturnsEverythingSortedById()
    {
        SetUpCollection("businessTypes", new BusinessType { Id = 1 });

        Assert.Single(await new MongoBusinessTypeRepository(_context).GetAllAsync());
        AssertQuery("{}", "{ _id: 1 }");
    }

    [Fact]
    public async Task Authorities_GetAll_ReturnsEverythingSortedById()
    {
        SetUpCollection("authorities", new Authority { Id = 197 });

        Assert.Single(await new MongoLocalAuthorityRepository(_context).GetAllAsync());
        AssertQuery("{}", "{ _id: 1 }");
    }

    [Fact]
    public async Task Authorities_GetById_FiltersById()
    {
        SetUpCollection("authorities", new Authority { Id = 197 });

        Assert.Equal(197, (await new MongoLocalAuthorityRepository(_context).GetByIdAsync(197))!.Id);
        AssertQuery("{ _id: 197 }");
    }

    [Fact]
    public async Task Authorities_GetByCountryId_FiltersByCountry()
    {
        SetUpCollection("authorities", new Authority { Id = 197, CountryId = 3 });

        Assert.Single(await new MongoLocalAuthorityRepository(_context).GetByCountryIdAsync(3));
        AssertQuery("{ countryId: 3 }");
    }

    [Fact]
    public async Task Establishments_GetById_ReturnsMatchOrNull()
    {
        var repository = new MongoEstablishmentRepository(_context);

        SetUpCollection("establishments", new Establishment { Id = 5 });
        Assert.Equal(5, (await repository.GetByFhrsIdAsync(5))!.Id);
        AssertQuery("{ _id: 5 }");

        SetUpCollection<Establishment>("establishments");
        Assert.Null(await repository.GetByFhrsIdAsync(6));
    }

    [Fact]
    public async Task Establishments_Search_AppliesFiltersPagingAndCount()
    {
        const string expectedFilter = "{ businessTypeId: 1, localAuthorityCode: { $in: ['760', '761'] } }";
        BsonDocument? countFilter = null;
        var collection = SetUpCollection("establishments", new Establishment { Id = 5 });
        collection.CountDocumentsAsync(
                Arg.Any<FilterDefinition<Establishment>>(), Arg.Any<CountOptions>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                countFilter = call.Arg<FilterDefinition<Establishment>>().Render(new RenderArgs<Establishment>(
                    BsonSerializer.LookupSerializer<Establishment>(), BsonSerializer.SerializerRegistry));
                return 101L;
            });

        var page = await new MongoEstablishmentRepository(_context).SearchAsync(new EstablishmentFilter
        {
            BusinessTypeId = 1,
            LocalAuthorityCodes = ["760", "761"],
            PageNumber = 3,
            PageSize = 50
        });

        Assert.Single(page.Items);
        Assert.Equal((101, 3, 50, 3), (page.TotalCount, page.PageNumber, page.PageSize, page.TotalPages));
        AssertQuery(expectedFilter, "{ _id: 1 }");
        Assert.Equal(BsonDocument.Parse(expectedFilter), countFilter);
        Assert.Equal((100, 50), (_skip, _limit));
    }

    [Fact]
    public async Task Establishments_SearchWithoutFilters_MatchesEverything()
    {
        SetUpCollection<Establishment>("establishments");

        await new MongoEstablishmentRepository(_context).SearchAsync(new EstablishmentFilter());

        AssertQuery("{}", "{ _id: 1 }");
        Assert.Equal((0, 20), (_skip, _limit));
    }

    [Fact]
    public async Task ScoreDescriptors_MatchesOnlyCategoriesWithAScore()
    {
        SetUpCollection("scoreDescriptors", new ScoreDescriptor { Id = 7 });

        await new MongoScoreDescriptorRepository(_context).GetByScoresAsync(new InspectionScores(5, null, 10));

        AssertQuery(
            "{ $or: [{ scoreCategory: 'Hygiene', score: 5 }, { scoreCategory: 'Confidence', score: 10 }] }",
            "{ _id: 1 }");
    }

    [Fact]
    public async Task ScoreDescriptors_WithoutAnyScore_ReturnsEmptyWithoutQuerying()
    {
        Assert.Empty(await new MongoScoreDescriptorRepository(_context)
            .GetByScoresAsync(new InspectionScores(null, null, null)));
        Assert.Null(_filter);
    }

    [Fact]
    public void NewModelFields_RoundTripWithCamelCaseNames()
    {
        var doc = new Establishment { Id = 1, Scores = new InspectionScores(5, 10, null) }.ToBsonDocument();

        Assert.Equal(
            BsonDocument.Parse("{ hygiene: 5, structural: 10, confidenceInManagement: null }"),
            doc["scores"].AsBsonDocument);
        Assert.Equal(
            new InspectionScores(5, 10, null),
            BsonSerializer.Deserialize<Establishment>(doc).Scores);
        Assert.Equal(3, new Authority { CountryId = 3 }.ToBsonDocument()["countryId"].AsInt32);

        Assert.Null(BsonSerializer.Deserialize<Establishment>(new BsonDocument("_id", 1)).Scores);
        Assert.Null(BsonSerializer.Deserialize<Authority>(new BsonDocument("_id", 1)).CountryId);
    }
}
