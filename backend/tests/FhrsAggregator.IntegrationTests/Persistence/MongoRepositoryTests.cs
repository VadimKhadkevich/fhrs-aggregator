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

    private IMongoCollection<Establishment> SetUpProjectedEstablishments(params BsonDocument[] existingDocs)
    {
        var cursor = Substitute.For<IAsyncCursor<BsonDocument>>();
        cursor.MoveNextAsync(Arg.Any<CancellationToken>()).Returns(true, false);
        cursor.Current.Returns(existingDocs);

        var collection = Substitute.For<IMongoCollection<Establishment>>();
        collection.FindAsync(
                Arg.Any<FilterDefinition<Establishment>>(),
                Arg.Any<FindOptions<Establishment, BsonDocument>>(),
                Arg.Any<CancellationToken>())
            .Returns(cursor);

        _database.GetCollection<Establishment>("establishments", Arg.Any<MongoCollectionSettings>())
            .Returns(collection);
        return collection;
    }

    [Fact]
    public async Task Establishments_UpsertMany_InsertsNew_UpdatesChangedRatingDate_SkipsUnchanged()
    {
        var collection = SetUpProjectedEstablishments(
            new BsonDocument { { "_id", 1 }, { "ratingDate", "2024-01-01" } },
            new BsonDocument { { "_id", 2 }, { "ratingDate", "2024-01-01" } },
            new BsonDocument { { "_id", 4 }, { "ratingDate", BsonNull.Value } },
            new BsonDocument { { "_id", 5 }, { "ratingDate", BsonNull.Value } });

        IReadOnlyList<WriteModel<Establishment>>? capturedWrites = null;
        BulkWriteOptions? capturedOptions = null;
        collection.BulkWriteAsync(
                Arg.Any<IEnumerable<WriteModel<Establishment>>>(),
                Arg.Any<BulkWriteOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                capturedWrites = call.Arg<IEnumerable<WriteModel<Establishment>>>().ToList();
                capturedOptions = call.Arg<BulkWriteOptions>();
                return Task.FromResult<BulkWriteResult<Establishment>>(null!);
            });

        var batch = new[]
        {
            new Establishment { Id = 1, Name = "Unchanged", RatingDate = "2024-01-01", RatingValue = "5", SchemeType = "FHRS" },
            new Establishment { Id = 2, Name = "Updated Date", RatingDate = "2025-02-01", RatingValue = "4", SchemeType = "FHRS" },
            new Establishment { Id = 3, Name = "Brand New", RatingDate = "2025-03-01", RatingValue = "Exempt", SchemeType = "FHRS" },
            new Establishment { Id = 4, Name = "Both Null Date", RatingDate = null, RatingValue = "AwaitingInspection", SchemeType = "FHRS" },
            new Establishment { Id = 5, Name = "Null To Rated", RatingDate = "2025-03-10", RatingValue = "5", SchemeType = "FHRS" }
        };

        var result = await new MongoEstablishmentRepository(_context).UpsertManyAsync(batch);

        Assert.Equal(new UpsertBatchResult(Inserted: 1, Updated: 2, Unchanged: 2), result);
        Assert.NotNull(capturedOptions);
        Assert.False(capturedOptions!.IsOrdered);
        Assert.NotNull(capturedWrites);
        Assert.Equal(3, capturedWrites!.Count);

        var writtenIds = capturedWrites
            .Select(w => Assert.IsType<ReplaceOneModel<Establishment>>(w))
            .Select(m =>
            {
                Assert.True(m.IsUpsert);
                return m.Replacement.Id;
            })
            .OrderBy(id => id)
            .ToArray();

        Assert.Equal([2, 3, 5], writtenIds);
    }

    [Fact]
    public async Task Establishments_UpsertMany_AllUnchanged_SkipsBulkWrite()
    {
        var collection = SetUpProjectedEstablishments(
            new BsonDocument { { "_id", 1 }, { "ratingDate", "2024-01-01" } });

        var result = await new MongoEstablishmentRepository(_context).UpsertManyAsync(
            [new Establishment { Id = 1, RatingDate = "2024-01-01", SchemeType = "FHRS" }]);

        Assert.Equal(new UpsertBatchResult(Inserted: 0, Updated: 0, Unchanged: 1), result);
        await collection.DidNotReceive().BulkWriteAsync(
            Arg.Any<IEnumerable<WriteModel<Establishment>>>(),
            Arg.Any<BulkWriteOptions>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Establishments_UpsertMany_EmptyBatch_DoesNotQueryOrWrite()
    {
        var collection = SetUpProjectedEstablishments();

        var result = await new MongoEstablishmentRepository(_context).UpsertManyAsync([]);

        Assert.Equal(new UpsertBatchResult(0, 0, 0), result);
        await collection.DidNotReceive().FindAsync(
            Arg.Any<FilterDefinition<Establishment>>(),
            Arg.Any<FindOptions<Establishment, BsonDocument>>(),
            Arg.Any<CancellationToken>());
        await collection.DidNotReceive().BulkWriteAsync(
            Arg.Any<IEnumerable<WriteModel<Establishment>>>(),
            Arg.Any<BulkWriteOptions>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReferenceRepositories_UpsertMany_BulkUpsertsDeduplicatedEntities()
    {
        var countries = SetUpCollection<Country>("countries");
        IReadOnlyList<WriteModel<Country>>? countryWrites = null;
        countries.BulkWriteAsync(Arg.Any<IEnumerable<WriteModel<Country>>>(), Arg.Any<BulkWriteOptions>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                countryWrites = call.Arg<IEnumerable<WriteModel<Country>>>().ToList();
                return Task.FromResult<BulkWriteResult<Country>>(null!);
            });

        await new MongoCountryRepository(_context).UpsertManyAsync(
        [
            new Country { Id = 1, Name = "Old" },
            new Country { Id = 1, Name = "England" },
            new Country { Id = 3, Name = "Scotland" }
        ]);

        Assert.NotNull(countryWrites);
        Assert.Equal(2, countryWrites!.Count);
        var replacements = countryWrites.Select(w => Assert.IsType<ReplaceOneModel<Country>>(w)).ToList();
        Assert.All(replacements, r => Assert.True(r.IsUpsert));
        Assert.Contains(replacements, r => r.Replacement.Id == 1 && r.Replacement.Name == "England");
        Assert.Contains(replacements, r => r.Replacement.Id == 3 && r.Replacement.Name == "Scotland");

        var regions = SetUpCollection<Region>("regions");
        await new MongoRegionRepository(_context).UpsertManyAsync([new Region { Id = 3, Name = "London" }]);
        await regions.Received(1).BulkWriteAsync(
            Arg.Is<IEnumerable<WriteModel<Region>>>(w => w.Count() == 1),
            Arg.Is<BulkWriteOptions>(o => !o.IsOrdered),
            Arg.Any<CancellationToken>());

        var authorities = SetUpCollection<Authority>("authorities");
        await new MongoLocalAuthorityRepository(_context).UpsertManyAsync([new Authority { Id = 197, Name = "Aberdeen City" }]);
        await authorities.Received(1).BulkWriteAsync(
            Arg.Is<IEnumerable<WriteModel<Authority>>>(w => w.Count() == 1),
            Arg.Is<BulkWriteOptions>(o => !o.IsOrdered),
            Arg.Any<CancellationToken>());

        var businessTypes = SetUpCollection<BusinessType>("businessTypes");
        await new MongoBusinessTypeRepository(_context).UpsertManyAsync([new BusinessType { Id = 1, Name = "Restaurant" }]);
        await businessTypes.Received(1).BulkWriteAsync(
            Arg.Is<IEnumerable<WriteModel<BusinessType>>>(w => w.Count() == 1),
            Arg.Is<BulkWriteOptions>(o => !o.IsOrdered),
            Arg.Any<CancellationToken>());

        var descriptors = SetUpCollection<ScoreDescriptor>("scoreDescriptors");
        await new MongoScoreDescriptorRepository(_context).UpsertManyAsync([new ScoreDescriptor { Id = 7, ScoreCategory = "Hygiene", Score = 5, Description = "Good" }]);
        await descriptors.Received(1).BulkWriteAsync(
            Arg.Is<IEnumerable<WriteModel<ScoreDescriptor>>>(w => w.Count() == 1),
            Arg.Is<BulkWriteOptions>(o => !o.IsOrdered),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReferenceRepositories_UpsertMany_EmptyBatch_SkipsBulkWrite()
    {
        var countries = SetUpCollection<Country>("countries");

        await new MongoCountryRepository(_context).UpsertManyAsync([]);

        await countries.DidNotReceive().BulkWriteAsync(
            Arg.Any<IEnumerable<WriteModel<Country>>>(),
            Arg.Any<BulkWriteOptions>(),
            Arg.Any<CancellationToken>());
    }
}
