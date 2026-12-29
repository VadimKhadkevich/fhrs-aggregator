using System.Text;
using FhrsAggregator.Application.Establishments;
using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.ValueObjects;

namespace FhrsAggregator.UnitTests.Application;

public sealed class EstablishmentCsvParserTests
{
    private const string FullHeader =
        "AddressLine1,AddressLine2,AddressLine3,AddressLine4,BusinessTypeID,FHRSID,BusinessName,BusinessType," +
        "ConfidenceInManagement,Hygiene,Latitude,LocalAuthorityBusinessID,LocalAuthorityCode,LocalAuthorityName," +
        "Longitude,NewRatingPending,PostCode,RatingDate,RatingKey,RatingValue,RightToReply,SchemeType,Structural";

    private static async Task<List<CsvRowParseResult>> ParseCsvAsync(string csv, bool includeBom = false)
    {
        var preamble = includeBom ? Encoding.UTF8.GetPreamble() : [];
        var body = Encoding.UTF8.GetBytes(csv);
        var bytes = new byte[preamble.Length + body.Length];
        preamble.CopyTo(bytes, 0);
        body.CopyTo(bytes, preamble.Length);

        await using var stream = new MemoryStream(bytes);
        var results = new List<CsvRowParseResult>();
        await foreach (var item in EstablishmentCsvParser.ParseAsync(stream))
        {
            results.Add(item);
        }

        return results;
    }

    [Fact]
    public async Task ParseAsync_SampleFhrsRow_MapsAllEstablishmentFields()
    {
        var csv = $"{FullHeader}\r\n" +
                  "72 Regent Street,,Cambridge,Cambridgeshire,1,1472964,@72.China,Restaurant/Cafe/Canteen," +
                  "5,5,52.2003982,9200874,027,Cambridge City,0.1261394,False,CB2 1DP,2026-03-24,fhrs_4_en-GB,4,,FHRS,10\r\n";

        var row = Assert.Single(await ParseCsvAsync(csv, includeBom: true));
        Assert.Equal(CsvRowStatus.Valid, row.Status);

        var entity = Assert.IsType<Establishment>(row.Establishment);
        Assert.Equal(1472964, entity.Id);
        Assert.Equal(1, entity.BusinessTypeId);
        Assert.Equal("@72.China", entity.Name);
        Assert.Equal("72 Regent Street, Cambridge, Cambridgeshire", entity.Address);
        Assert.Equal("027", entity.LocalAuthorityCode);
        Assert.Equal("2026-03-24", entity.RatingDate);
        Assert.Equal("4", entity.RatingValue);
        Assert.Equal("FHRS", entity.SchemeType);
        Assert.Equal(new InspectionScores(Hygiene: 5, Structural: 10, ConfidenceInManagement: 5), entity.Scores);
    }

    [Theory]
    [InlineData("4")]
    [InlineData("5")]
    [InlineData("AwaitingInspection")]
    [InlineData("2")]
    [InlineData("Exempt")]
    [InlineData("3")]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData("AwaitingPublication")]
    [InlineData("Improvement Required")]
    [InlineData("Pass")]
    [InlineData("Awaiting Inspection")]
    [InlineData("Pass and Eat Safe")]
    public async Task ParseAsync_PreservesAllKnownStringRatingValues(string ratingValue)
    {
        var csv = $"FHRSID,SchemeType,BusinessName,BusinessTypeID,LocalAuthorityCode,RatingValue,RatingDate\n" +
                  $"100,FHRS,Test Cafe,1,027,{ratingValue},2025-01-15\n";

        var row = Assert.Single(await ParseCsvAsync(csv));
        Assert.Equal(CsvRowStatus.Valid, row.Status);
        Assert.Equal(ratingValue, row.Establishment!.RatingValue);
    }

    [Fact]
    public async Task ParseAsync_FiltersNonFhrsSchemeTypes_AndNormalizesFhrsCase()
    {
        var csv = "FHRSID,SchemeType,BusinessName,BusinessTypeID,LocalAuthorityCode,RatingValue,RatingDate\n" +
                  "1,FHIS,Scottish Shop,1,760,Pass,2025-01-01\n" +
                  "2,,Unknown Scheme,1,760,5,2025-01-01\n" +
                  "3,fhrs,Lowercase Fhrs,1,027,5,2025-01-01\n";

        var rows = await ParseCsvAsync(csv);

        Assert.Equal(3, rows.Count);
        Assert.Equal(CsvRowStatus.SkippedNonFhrs, rows[0].Status);
        Assert.Equal(CsvRowStatus.SkippedNonFhrs, rows[1].Status);
        Assert.Equal(CsvRowStatus.Valid, rows[2].Status);
        Assert.Equal("FHRS", rows[2].Establishment!.SchemeType);
    }

    [Fact]
    public async Task ParseAsync_InvalidFhrsId_ReturnsSkippedInvalid()
    {
        var csv = "FHRSID,SchemeType,BusinessName,BusinessTypeID,LocalAuthorityCode,RatingValue,RatingDate\n" +
                  "not-an-int,FHRS,Bad Id,1,027,5,2025-01-01\n" +
                  "0,FHRS,Zero Id,1,027,5,2025-01-01\n" +
                  "-5,FHRS,Negative Id,1,027,5,2025-01-01\n";

        var rows = await ParseCsvAsync(csv);

        Assert.All(rows, r => Assert.Equal(CsvRowStatus.SkippedInvalid, r.Status));
    }

    [Fact]
    public async Task ParseAsync_TruncatedRowMissingRequiredColumns_ReturnsSkippedInvalid()
    {
        var csv = "FHRSID,SchemeType,BusinessName,BusinessTypeID,LocalAuthorityCode,RatingValue,RatingDate\n" +
                  "42,FHRS,Truncated Cafe\n";

        var row = Assert.Single(await ParseCsvAsync(csv));
        Assert.Equal(CsvRowStatus.SkippedInvalid, row.Status);
    }

    [Fact]
    public async Task ParseAsync_HandlesQuotedCommasEscapedQuotesEmptyRatingDateAndMissingScores()
    {
        var csv = "FHRSID,SchemeType,BusinessName,BusinessTypeID,LocalAuthorityCode,RatingValue,RatingDate,AddressLine1,AddressLine2\n" +
                  "42,FHRS,\"Joe's \"\"Best\"\", Cafe\",1,533,AwaitingInspection,,\"10 High St, Suite 2\",\n";

        var row = Assert.Single(await ParseCsvAsync(csv));
        Assert.Equal(CsvRowStatus.Valid, row.Status);
        Assert.Equal("Joe's \"Best\", Cafe", row.Establishment!.Name);
        Assert.Equal("10 High St, Suite 2", row.Establishment.Address);
        Assert.Null(row.Establishment.RatingDate);
        Assert.Null(row.Establishment.Scores);
    }

    [Theory]
    [InlineData("")]
    [InlineData("FHRSID,BusinessName\n1,OnlyTwoHeaders\n")]
    [InlineData("FHRSID,SchemeType,BusinessName,BusinessTypeID,LocalAuthorityCode,RatingValue,RatingDate\n1,FHRS,\"Unclosed Quote,1,027,5,2025-01-01\n2,FHRS,Next Row,1,027,5,2025-01-01\n")]
    public async Task ParseAsync_EmptyMissingHeadersOrUnclosedQuote_ThrowsFormatException(string csv)
    {
        await Assert.ThrowsAsync<FormatException>(() => ParseCsvAsync(csv));
    }
}
