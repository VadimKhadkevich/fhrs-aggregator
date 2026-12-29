using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;

namespace FhrsAggregator.IntegrationTests.Persistence;

public sealed class MongoModelSerializationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void MongoDbContext_UsesExpectedDatabaseAndCollectionNames()
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MongoDbContext>();

        Assert.Equal("fhrs-data", context.Database.DatabaseNamespace.DatabaseName);
        Assert.Equal("authorities", context.Authorities.CollectionNamespace.CollectionName);
        Assert.Equal("businessTypes", context.BusinessTypes.CollectionNamespace.CollectionName);
        Assert.Equal("countries", context.Countries.CollectionNamespace.CollectionName);
        Assert.Equal("establishments", context.Establishments.CollectionNamespace.CollectionName);
        Assert.Equal("regions", context.Regions.CollectionNamespace.CollectionName);
        Assert.Equal("scoreDescriptors", context.ScoreDescriptors.CollectionNamespace.CollectionName);
    }

    [Fact]
    public void Country_RoundTripsToBsonWithExpectedFieldNames()
    {
        MongoClassMapConfiguration.Register();
        var entity = new Country { Id = 1, Name = "England" };

        var doc = entity.ToBsonDocument();
        Assert.Equal(1, doc["_id"].AsInt32);
        Assert.Equal("England", doc["name"].AsString);

        var deserialized = BsonSerializer.Deserialize<Country>(doc);
        Assert.Equal(entity.Id, deserialized.Id);
        Assert.Equal(entity.Name, deserialized.Name);
    }

    [Fact]
    public void Region_RoundTripsToBsonWithExpectedFieldNames()
    {
        MongoClassMapConfiguration.Register();
        var entity = new Region { Id = 3, Name = "London" };

        var doc = entity.ToBsonDocument();
        Assert.Equal(3, doc["_id"].AsInt32);
        Assert.Equal("London", doc["name"].AsString);

        var deserialized = BsonSerializer.Deserialize<Region>(doc);
        Assert.Equal(entity.Id, deserialized.Id);
        Assert.Equal(entity.Name, deserialized.Name);
    }

    [Fact]
    public void Authority_RoundTripsToBsonWithExpectedFieldNames()
    {
        MongoClassMapConfiguration.Register();
        var entity = new Authority
        {
            Id = 197,
            AuthorityName = "Aberdeen City",
            Name = "Aberdeen City",
            EstablishmentCount = 2235,
            LocalAuthorityCode = "760"
        };

        var doc = entity.ToBsonDocument();
        Assert.Equal(197, doc["_id"].AsInt32);
        Assert.Equal("Aberdeen City", doc["authorityName"].AsString);
        Assert.Equal("Aberdeen City", doc["name"].AsString);
        Assert.Equal(2235, doc["establishmentCount"].AsInt32);
        Assert.Equal("760", doc["localAuthorityCode"].AsString);

        var deserialized = BsonSerializer.Deserialize<Authority>(doc);
        Assert.Equal(entity.Id, deserialized.Id);
        Assert.Equal(entity.AuthorityName, deserialized.AuthorityName);
        Assert.Equal(entity.Name, deserialized.Name);
        Assert.Equal(entity.EstablishmentCount, deserialized.EstablishmentCount);
        Assert.Equal(entity.LocalAuthorityCode, deserialized.LocalAuthorityCode);
    }

    [Fact]
    public void ScoreDescriptor_RoundTripsToBsonWithExpectedFieldNames()
    {
        MongoClassMapConfiguration.Register();
        var entity = new ScoreDescriptor
        {
            Id = 7,
            ScoreCategory = "Hygiene",
            Score = 5,
            Description = "Good"
        };

        var doc = entity.ToBsonDocument();
        Assert.Equal(7, doc["_id"].AsInt32);
        Assert.Equal("Hygiene", doc["scoreCategory"].AsString);
        Assert.Equal(5, doc["score"].AsInt32);
        Assert.Equal("Good", doc["description"].AsString);

        var deserialized = BsonSerializer.Deserialize<ScoreDescriptor>(doc);
        Assert.Equal(entity.Id, deserialized.Id);
        Assert.Equal(entity.ScoreCategory, deserialized.ScoreCategory);
        Assert.Equal(entity.Score, deserialized.Score);
        Assert.Equal(entity.Description, deserialized.Description);
    }

    [Fact]
    public void BusinessType_RoundTripsToBsonWithExpectedFieldNames()
    {
        MongoClassMapConfiguration.Register();
        var entity = new BusinessType { Id = 1, Name = "Restaurant/Cafe/Canteen" };

        var doc = entity.ToBsonDocument();
        Assert.Equal(1, doc["_id"].AsInt32);
        Assert.Equal("Restaurant/Cafe/Canteen", doc["name"].AsString);

        var deserialized = BsonSerializer.Deserialize<BusinessType>(doc);
        Assert.Equal(entity.Id, deserialized.Id);
        Assert.Equal(entity.Name, deserialized.Name);
    }

    [Fact]
    public void Establishment_RoundTripsToBsonWithExpectedFieldNames()
    {
        MongoClassMapConfiguration.Register();
        var entity = new Establishment
        {
            Id = 414671,
            BusinessTypeId = 1,
            Name = "50 Kalo",
            Address = "7 NORTHUMBERLAND AVENUE, LONDON",
            LocalAuthorityCode = "533",
            RatingDate = "2021-04-28T00:00:00",
            RatingValue = "5",
            SchemeType = "FHRS"
        };

        var doc = entity.ToBsonDocument();
        Assert.Equal(414671, doc["_id"].AsInt32);
        Assert.Equal(1, doc["businessTypeId"].AsInt32);
        Assert.Equal("50 Kalo", doc["name"].AsString);
        Assert.Equal("7 NORTHUMBERLAND AVENUE, LONDON", doc["address"].AsString);
        Assert.Equal("533", doc["localAuthorityCode"].AsString);
        Assert.Equal("2021-04-28T00:00:00", doc["ratingDate"].AsString);
        Assert.Equal("5", doc["ratingValue"].AsString);
        Assert.Equal("FHRS", doc["schemeType"].AsString);

        var deserialized = BsonSerializer.Deserialize<Establishment>(doc);
        Assert.Equal(entity.Id, deserialized.Id);
        Assert.Equal(entity.BusinessTypeId, deserialized.BusinessTypeId);
        Assert.Equal(entity.Name, deserialized.Name);
        Assert.Equal(entity.Address, deserialized.Address);
        Assert.Equal(entity.LocalAuthorityCode, deserialized.LocalAuthorityCode);
        Assert.Equal(entity.RatingDate, deserialized.RatingDate);
        Assert.Equal(entity.RatingValue, deserialized.RatingValue);
        Assert.Equal(entity.SchemeType, deserialized.SchemeType);
    }
}
