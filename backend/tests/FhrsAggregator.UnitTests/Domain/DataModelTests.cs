using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.UnitTests.Domain;

public sealed class DataModelTests
{
    [Fact]
    public void Country_StoresExpectedFields()
    {
        var country = new Country { Id = 1, Name = "England" };

        Assert.Equal(1, country.Id);
        Assert.Equal("England", country.Name);
    }

    [Fact]
    public void Region_StoresExpectedFields()
    {
        var region = new Region { Id = 3, Name = "London" };

        Assert.Equal(3, region.Id);
        Assert.Equal("London", region.Name);
    }

    [Fact]
    public void Authority_StoresExpectedFields()
    {
        var authority = new Authority
        {
            Id = 197,
            AuthorityName = "Aberdeen City",
            Name = "Aberdeen City",
            EstablishmentCount = 2235,
            LocalAuthorityCode = "760"
        };

        Assert.Equal(197, authority.Id);
        Assert.Equal("Aberdeen City", authority.AuthorityName);
        Assert.Equal("Aberdeen City", authority.Name);
        Assert.Equal(2235, authority.EstablishmentCount);
        Assert.Equal("760", authority.LocalAuthorityCode);
    }

    [Fact]
    public void ScoreDescriptor_StoresExpectedFields()
    {
        var descriptor = new ScoreDescriptor
        {
            Id = 7,
            ScoreCategory = "Hygiene",
            Score = 5,
            Description = "Good"
        };

        Assert.Equal(7, descriptor.Id);
        Assert.Equal("Hygiene", descriptor.ScoreCategory);
        Assert.Equal(5, descriptor.Score);
        Assert.Equal("Good", descriptor.Description);
    }

    [Fact]
    public void BusinessType_StoresExpectedFields()
    {
        var businessType = new BusinessType
        {
            Id = 1,
            Name = "Restaurant/Cafe/Canteen"
        };

        Assert.Equal(1, businessType.Id);
        Assert.Equal("Restaurant/Cafe/Canteen", businessType.Name);
    }

    [Fact]
    public void Establishment_FormatAddress_CombinesNonEmptyAddressLines()
    {
        var formatted = Establishment.FormatAddress(
            "7 NORTHUMBERLAND AVENUE",
            "",
            "  LONDON  ",
            null);

        Assert.Equal("7 NORTHUMBERLAND AVENUE, LONDON", formatted);
    }

    [Fact]
    public void Establishment_StoresExpectedFields()
    {
        var establishment = new Establishment
        {
            Id = 414671,
            BusinessTypeId = 1,
            Name = "50 Kalo",
            Address = Establishment.FormatAddress("7 NORTHUMBERLAND AVENUE", "", "LONDON", ""),
            LocalAuthorityCode = "533",
            RatingDate = "2021-04-28T00:00:00",
            RatingValue = "5",
            SchemeType = "FHRS"
        };

        Assert.Equal(414671, establishment.Id);
        Assert.Equal(1, establishment.BusinessTypeId);
        Assert.Equal("50 Kalo", establishment.Name);
        Assert.Equal("7 NORTHUMBERLAND AVENUE, LONDON", establishment.Address);
        Assert.Equal("533", establishment.LocalAuthorityCode);
        Assert.Equal("2021-04-28T00:00:00", establishment.RatingDate);
        Assert.Equal("5", establishment.RatingValue);
        Assert.Equal("FHRS", establishment.SchemeType);
    }
}
