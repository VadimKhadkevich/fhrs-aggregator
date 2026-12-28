using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.ValueObjects;

namespace FhrsAggregator.UnitTests.Domain;

public sealed class EstablishmentTests
{
    [Theory]
    [InlineData("5", 5)]
    [InlineData("0", 0)]
    [InlineData("3", 3)]
    public void TryGetNumericRating_ValidFhrsScore_ReturnsInt(string ratingValue, int expected)
    {
        var establishment = new Establishment { RatingValue = ratingValue };

        Assert.Equal(expected, establishment.TryGetNumericRating());
    }

    [Theory]
    [InlineData("Pass")]
    [InlineData("Exempt")]
    [InlineData("AwaitingInspection")]
    [InlineData("6")]
    [InlineData("-1")]
    [InlineData("")]
    public void TryGetNumericRating_NonNumericOrOutOfRange_ReturnsNull(string ratingValue)
    {
        var establishment = new Establishment { RatingValue = ratingValue };

        Assert.Null(establishment.TryGetNumericRating());
    }

    [Theory]
    [InlineData("AwaitingInspection", true)]
    [InlineData("Awaiting Inspection", true)]
    [InlineData("5", false)]
    [InlineData("Pass", false)]
    public void IsAwaitingInspection_ReturnsExpected(string ratingValue, bool expected)
    {
        var establishment = new Establishment { RatingValue = ratingValue };

        Assert.Equal(expected, establishment.IsAwaitingInspection());
    }

    [Fact]
    public void Address_ToFormattedString_SkipsEmptyLines()
    {
        var address = new Address("7 NORTHUMBERLAND AVENUE", "", "LONDON", "  ", "WC2N 5BY");

        Assert.Equal("7 NORTHUMBERLAND AVENUE, LONDON, WC2N 5BY", address.ToFormattedString());
    }

    [Theory]
    [InlineData(-91, 0)]
    [InlineData(91, 0)]
    [InlineData(0, -181)]
    [InlineData(0, 181)]
    public void GeoLocation_InvalidCoordinates_ThrowsArgumentOutOfRangeException(decimal lat, decimal lon)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GeoLocation(lat, lon));
    }

    [Fact]
    public void GeoLocation_ValidCoordinates_StoresValues()
    {
        var location = new GeoLocation(51.5071501m, -0.1267294m);

        Assert.Equal(51.5071501m, location.Latitude);
        Assert.Equal(-0.1267294m, location.Longitude);
    }
}
