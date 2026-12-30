using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FhrsAggregator.Api.Security;
using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.ValueObjects;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace FhrsAggregator.IntegrationTests.Api;

public sealed class ApiEndpointTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public ApiEndpointTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task<JsonElement> GetJson(string url, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var response = await _client.GetAsync(url);
        Assert.Equal(expected, response.StatusCode);
        if (expected != HttpStatusCode.OK)
        {
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task GetRegions_ReturnsAll()
    {
        _factory.Regions.GetAllAsync(Arg.Any<CancellationToken>()).Returns([new Region { Id = 3, Name = "London" }]);

        var item = Assert.Single((await GetJson("/api/regions")).EnumerateArray());
        Assert.Equal(3, item.GetProperty("id").GetInt32());
        Assert.Equal("London", item.GetProperty("name").GetString());
    }

    [Fact]
    public async Task GetCountries_ReturnsAll()
    {
        _factory.Countries.GetAllAsync(Arg.Any<CancellationToken>()).Returns([new Country { Id = 1, Name = "England" }]);

        var item = Assert.Single((await GetJson("/api/countries")).EnumerateArray());
        Assert.Equal("England", item.GetProperty("name").GetString());
    }

    [Fact]
    public async Task GetBusinessTypes_ReturnsAll()
    {
        _factory.BusinessTypes.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns([new BusinessType { Id = 7843, Name = "Pub/bar/nightclub" }]);

        var item = Assert.Single((await GetJson("/api/businessTypes")).EnumerateArray());
        Assert.Equal(7843, item.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task GetAuthorities_ReturnsAll()
    {
        _factory.Authorities.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns([new Authority { Id = 197, LocalAuthorityCode = "760", CountryId = 3 }]);

        var item = Assert.Single((await GetJson("/api/authorities")).EnumerateArray());
        Assert.Equal("760", item.GetProperty("localAuthorityCode").GetString());
        Assert.Equal(3, item.GetProperty("countryId").GetInt32());
    }

    [Fact]
    public async Task GetScoreDescriptors_ReturnsMatchesForEstablishment()
    {
        var scores = new InspectionScores(5, 5, 5);
        _factory.Establishments.GetByFhrsIdAsync(414671, Arg.Any<CancellationToken>())
            .Returns(new Establishment { Id = 414671, Scores = scores });
        _factory.ScoreDescriptors.GetByScoresAsync(scores, Arg.Any<CancellationToken>())
            .Returns([new ScoreDescriptor { Id = 7, ScoreCategory = "Hygiene", Score = 5, Description = "Good" }]);

        var item = Assert.Single((await GetJson("/api/scoreDescriptors?establishmentId=414671")).EnumerateArray());
        Assert.Equal("Hygiene", item.GetProperty("scoreCategory").GetString());
    }

    [Fact]
    public async Task GetEstablishmentById_ReturnsEstablishment()
    {
        _factory.Establishments.GetByFhrsIdAsync(414671, Arg.Any<CancellationToken>())
            .Returns(new Establishment { Id = 414671, Name = "50 Kalo" });

        Assert.Equal("50 Kalo", (await GetJson("/api/establishments/414671")).GetProperty("name").GetString());
    }

    [Theory]
    [InlineData("/api/establishments/99")]
    [InlineData("/api/scoreDescriptors?establishmentId=99")]
    public async Task UnknownEstablishment_ReturnsNotFound(string url)
    {
        _factory.Establishments.GetByFhrsIdAsync(99, Arg.Any<CancellationToken>()).Returns((Establishment?)null);

        var problem = await GetJson(url, HttpStatusCode.NotFound);
        Assert.Contains("99", problem.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("", 1, 20)]
    [InlineData("?pageNumber=3&pageSize=200", 3, 200)]
    [InlineData("?pageNumber=10737418&pageSize=1", 10737418, 1)]
    public async Task GetEstablishments_AppliesPaging(string queryString, int pageNumber, int pageSize)
    {
        _factory.Establishments.SearchAsync(
                new EstablishmentFilter { PageNumber = pageNumber, PageSize = pageSize },
                Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Establishment>([new Establishment { Id = 1 }], 401, pageNumber, pageSize));

        var page = await GetJson("/api/establishments" + queryString);

        Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(401, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(pageNumber, page.GetProperty("pageNumber").GetInt32());
        Assert.Equal(pageSize, page.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task GetEstablishments_AppliesAllFilters()
    {
        _factory.Authorities.GetByIdAsync(197, Arg.Any<CancellationToken>())
            .Returns(new Authority { Id = 197, LocalAuthorityCode = "760", CountryId = 3 });
        _factory.Establishments.SearchAsync(
                Arg.Is<EstablishmentFilter>(f =>
                    f.BusinessTypeId == 1 && f.LocalAuthorityCodes!.SequenceEqual(new[] { "760" })),
                Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Establishment>([new Establishment { Id = 5 }], 1, 1, 20));

        var page = await GetJson("/api/establishments?countryId=3&localAuthorityId=197&businessTypeId=1");

        Assert.Equal(5, Assert.Single(page.GetProperty("items").EnumerateArray()).GetProperty("id").GetInt32());
    }

    [Theory]
    [InlineData("establishments?pageNumber=0", "pageNumber")]
    [InlineData("establishments?pageNumber=10737419", "pageNumber")]
    [InlineData("establishments?pageSize=0", "pageSize")]
    [InlineData("establishments?pageSize=201", "pageSize")]
    [InlineData("establishments?countryId=0", "countryId")]
    [InlineData("establishments?localAuthorityId=-5", "localAuthorityId")]
    [InlineData("establishments?businessTypeId=-1", "businessTypeId")]
    [InlineData("establishments/0", "id")]
    [InlineData("scoreDescriptors?establishmentId=0", "establishmentId")]
    public async Task OutOfRangeValue_ReturnsValidationProblem(string path, string field)
    {
        var problem = await GetJson("/api/" + path, HttpStatusCode.BadRequest);

        Assert.Equal(field, Assert.Single(problem.GetProperty("errors").EnumerateObject()).Name);
    }

    [Theory]
    [InlineData("establishments?pageSize=abc", "pageSize")]
    [InlineData("establishments?countryId=99999999999", "countryId")]
    [InlineData("establishments/abc", "id")]
    [InlineData("scoreDescriptors", "establishmentId")]
    public async Task NonIntegerOrMissingValue_ReturnsProblemNamingTheField(string path, string field)
    {
        var problem = await GetJson("/api/" + path, HttpStatusCode.BadRequest);

        Assert.Contains(field, problem.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("201")]
    public async Task InvalidValue_ReturnsProblemEvenWhenJsonIsNotAccepted(string pageSize)
    {
        _client.DefaultRequestHeaders.Add("Accept", "text/html");

        var problem = await GetJson("/api/establishments?pageSize=" + pageSize, HttpStatusCode.BadRequest);

        Assert.Equal(400, problem.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task UnexpectedFailure_ReturnsServerErrorWithoutDetails()
    {
        _factory.Regions.GetAllAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("secret"));

        var problem = await GetJson("/api/regions", HttpStatusCode.InternalServerError);

        Assert.DoesNotContain("secret", problem.GetRawText());
    }

    [Fact]
    public async Task Swagger_DocumentsEveryEndpointAndLimits()
    {
        var paths = (await GetJson("/swagger/v1/swagger.json")).GetProperty("paths");

        string[] expected =
        [
            "/api/regions", "/api/authorities", "/api/countries", "/api/businessTypes",
            "/api/scoreDescriptors", "/api/reference-data/sync", "/api/establishments",
            "/api/establishments/{id}", "/api/establishments/populate"
        ];
        Assert.All(expected, path => Assert.True(paths.TryGetProperty(path, out _), path));

        var pageSize = paths.GetProperty("/api/establishments").GetProperty("get").GetProperty("parameters")
            .EnumerateArray().Single(p => p.GetProperty("name").GetString() == "pageSize");
        Assert.Equal(200, pageSize.GetProperty("schema").GetProperty("maximum").GetInt32());

        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/swagger/index.html")).StatusCode);
    }

    [Fact]
    public async Task Swagger_PopulateHasSecretHeaderAndFileField()
    {
        var document = await GetJson("/swagger/v1/swagger.json");

        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("PopulateSecret");
        Assert.Equal("apiKey", scheme.GetProperty("type").GetString());
        Assert.Equal("header", scheme.GetProperty("in").GetString());
        Assert.Equal(PopulateEndpointOptions.SecretHeaderName, scheme.GetProperty("name").GetString());

        var secured = document.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject(), (path, operation) => (path.Name, operation.Value))
            .Where(operation => operation.Value.TryGetProperty("security", out _))
            .ToDictionary(x => x.Name, x => x.Value);

        Assert.Equal(2, secured.Count);
        Assert.True(secured.TryGetValue("/api/establishments/populate", out var populate));
        Assert.True(secured.TryGetValue("/api/reference-data/sync", out var sync));

        Assert.True(Assert.Single(populate.GetProperty("security").EnumerateArray())
            .TryGetProperty("PopulateSecret", out _));
        Assert.True(Assert.Single(sync.GetProperty("security").EnumerateArray())
            .TryGetProperty("PopulateSecret", out _));

        var file = populate.GetProperty("requestBody").GetProperty("content").GetProperty("multipart/form-data")
            .GetProperty("schema").GetProperty("properties").GetProperty("file");
        Assert.Equal("binary", file.GetProperty("format").GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong-secret")]
    public async Task PopulateEstablishments_MissingOrInvalidSecret_ReturnsForbidden(string? secret)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/establishments/populate")
        {
            Content = new StringContent("FHRSID,SchemeType\n", Encoding.UTF8, "text/csv")
        };
        if (secret is not null)
        {
            request.Headers.Add(PopulateEndpointOptions.SecretHeaderName, secret);
        }

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        await _factory.Establishments.DidNotReceive()
            .UpsertManyAsync(Arg.Any<IEnumerable<Establishment>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PopulateEstablishments_MultipartCsvWithValidSecret_PopulatesOnlyFhrsRows()
    {
        const string csv =
            "AddressLine1,AddressLine2,AddressLine3,AddressLine4,BusinessTypeID,FHRSID,BusinessName,BusinessType," +
            "ConfidenceInManagement,Hygiene,Latitude,LocalAuthorityBusinessID,LocalAuthorityCode,LocalAuthorityName," +
            "Longitude,NewRatingPending,PostCode,RatingDate,RatingKey,RatingValue,RightToReply,SchemeType,Structural\n" +
            "72 Regent Street,,Cambridge,Cambridgeshire,1,1472964,@72.China,Restaurant/Cafe/Canteen," +
            "5,5,52.2,9200874,027,Cambridge City,0.12,False,CB2 1DP,2026-03-24,fhrs_4_en-GB,4,,FHRS,10\n" +
            "1 High St,,,Scotland,1,2000001,Scottish Shop,Retailers," +
            ",,,123,760,Aberdeen,,False,AB1 1AA,2026-01-01,fhis_pass,Pass,,FHIS,\n" +
            "2 High St,,,London,1,1472965,Exempt Place,Cafe," +
            ",,,124,533,Westminster,,False,WC2N 5BY,,fhrs_exempt,Exempt,,FHRS,\n";

        var saved = new System.Collections.Concurrent.ConcurrentBag<Establishment>();
        _factory.Establishments.UpsertManyAsync(Arg.Any<IEnumerable<Establishment>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var items = call.Arg<IEnumerable<Establishment>>().ToList();
                foreach (var item in items)
                {
                    saved.Add(item);
                }

                return Task.FromResult(new UpsertBatchResult(Inserted: items.Count, Updated: 0, Unchanged: 0));
            });

        using var multipart = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(csv));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        multipart.Add(fileContent, "file", "establishments.csv");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/establishments/populate")
        {
            Content = multipart
        };
        request.Headers.Add(PopulateEndpointOptions.SecretHeaderName, ApiFactory.PopulateSecret);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3, body.GetProperty("totalRowsRead").GetInt32());
        Assert.Equal(2, body.GetProperty("inserted").GetInt32());
        Assert.Equal(0, body.GetProperty("updated").GetInt32());
        Assert.Equal(0, body.GetProperty("unchanged").GetInt32());
        Assert.Equal(1, body.GetProperty("skippedNonFhrs").GetInt32());
        Assert.Equal(0, body.GetProperty("skippedInvalid").GetInt32());

        Assert.Equal(2, saved.Count);
        Assert.All(saved, e => Assert.Equal("FHRS", e.SchemeType));
        Assert.Contains(saved, e => e.Id == 1472964 && e.RatingValue == "4" && e.LocalAuthorityCode == "027");
        Assert.Contains(saved, e => e.Id == 1472965 && e.RatingValue == "Exempt" && e.RatingDate is null);
    }

    [Theory]
    [InlineData("text/csv")]
    [InlineData("text/plain")]
    [InlineData("application/octet-stream")]
    public async Task PopulateEstablishments_RawCsvContentTypesWithValidSecret_ReturnsSummary(string contentType)
    {
        const string csv =
            "FHRSID,SchemeType,BusinessName,BusinessTypeID,LocalAuthorityCode,RatingValue,RatingDate\n" +
            "10,FHRS,Cafe Ten,1,027,Pass and Eat Safe,2026-01-01\n";

        _factory.Establishments.UpsertManyAsync(Arg.Any<IEnumerable<Establishment>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new UpsertBatchResult(Inserted: 1, Updated: 0, Unchanged: 0)));

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/establishments/populate")
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes(csv))
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        request.Headers.Add(PopulateEndpointOptions.SecretHeaderName, ApiFactory.PopulateSecret);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, body.GetProperty("inserted").GetInt32());
    }

    [Fact]
    public async Task PopulateEstablishments_MissingRequiredCsvHeaders_ReturnsBadRequest()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/establishments/populate")
        {
            Content = new StringContent("OnlyOneHeader\nvalue\n", Encoding.UTF8, "text/csv")
        };
        request.Headers.Add(PopulateEndpointOptions.SecretHeaderName, ApiFactory.PopulateSecret);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task PopulateEstablishments_MultipartWithoutFile_ReturnsBadRequest()
    {
        using var multipart = new MultipartFormDataContent();
        multipart.Add(new StringContent("not-a-file"), "notes");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/establishments/populate")
        {
            Content = multipart
        };
        request.Headers.Add(PopulateEndpointOptions.SecretHeaderName, ApiFactory.PopulateSecret);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("--testboundary\r\nBadHeaderWithoutColon\r\n\r\nbody\r\n--testboundary--\r\n")]
    [InlineData("--testboundary\r\nContent-Disposition: form-data; name=\"file\"; filename=\"a.csv\"\r\n\r\nFHRSID,SchemeType")]
    public async Task PopulateEstablishments_MalformedOrTruncatedMultipartBody_ReturnsBadRequest(string multipartBody)
    {
        var raw = new ByteArrayContent(Encoding.UTF8.GetBytes(multipartBody));
        raw.Headers.ContentType = MediaTypeHeaderValue.Parse("multipart/form-data; boundary=testboundary");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/establishments/populate")
        {
            Content = raw
        };
        request.Headers.Add(PopulateEndpointOptions.SecretHeaderName, ApiFactory.PopulateSecret);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong-secret")]
    public async Task SyncReferenceData_MissingOrInvalidSecret_ReturnsForbidden(string? secret)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/reference-data/sync");
        if (secret is not null)
        {
            request.Headers.Add(PopulateEndpointOptions.SecretHeaderName, secret);
        }

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        await _factory.FhrsApiClient.DidNotReceive().GetCountriesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SyncReferenceData_ValidSecret_SyncsAllReferenceDataAndReturnsCounts()
    {
        _factory.FhrsApiClient.GetCountriesAsync(Arg.Any<CancellationToken>())
            .Returns([new Country { Id = 1, Name = "England" }]);
        _factory.FhrsApiClient.GetRegionsAsync(Arg.Any<CancellationToken>())
            .Returns([new Region { Id = 3, Name = "London" }, new Region { Id = 11, Name = "Scotland" }]);
        _factory.FhrsApiClient.GetAuthoritiesAsync(Arg.Any<CancellationToken>())
            .Returns([new Authority { Id = 197, Name = "Aberdeen City", AuthorityName = "Aberdeen City", LocalAuthorityCode = "760", CountryId = 3 }]);
        _factory.FhrsApiClient.GetBusinessTypesAsync(Arg.Any<CancellationToken>())
            .Returns([new BusinessType { Id = 1, Name = "Restaurant/Cafe/Canteen" }]);
        _factory.FhrsApiClient.GetScoreDescriptorsAsync(Arg.Any<CancellationToken>())
            .Returns([new ScoreDescriptor { Id = 7, ScoreCategory = "Hygiene", Score = 5, Description = "Good" }]);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/reference-data/sync");
        request.Headers.Add(PopulateEndpointOptions.SecretHeaderName, ApiFactory.PopulateSecret);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, body.GetProperty("countries").GetInt32());
        Assert.Equal(2, body.GetProperty("regions").GetInt32());
        Assert.Equal(1, body.GetProperty("authorities").GetInt32());
        Assert.Equal(1, body.GetProperty("businessTypes").GetInt32());
        Assert.Equal(1, body.GetProperty("scoreDescriptors").GetInt32());

        await _factory.Countries.Received(1).UpsertManyAsync(Arg.Any<IEnumerable<Country>>(), Arg.Any<CancellationToken>());
        await _factory.Regions.Received(1).UpsertManyAsync(Arg.Any<IEnumerable<Region>>(), Arg.Any<CancellationToken>());
        await _factory.Authorities.Received(1).UpsertManyAsync(Arg.Any<IEnumerable<Authority>>(), Arg.Any<CancellationToken>());
        await _factory.BusinessTypes.Received(1).UpsertManyAsync(Arg.Any<IEnumerable<BusinessType>>(), Arg.Any<CancellationToken>());
        await _factory.ScoreDescriptors.Received(1).UpsertManyAsync(Arg.Any<IEnumerable<ScoreDescriptor>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SyncReferenceData_UpstreamHttpError_ReturnsBadGatewayProblem()
    {
        _factory.FhrsApiClient.GetCountriesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Upstream 503"));
        _factory.FhrsApiClient.GetRegionsAsync(Arg.Any<CancellationToken>()).Returns([]);
        _factory.FhrsApiClient.GetAuthoritiesAsync(Arg.Any<CancellationToken>()).Returns([]);
        _factory.FhrsApiClient.GetBusinessTypesAsync(Arg.Any<CancellationToken>()).Returns([]);
        _factory.FhrsApiClient.GetScoreDescriptorsAsync(Arg.Any<CancellationToken>()).Returns([]);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/reference-data/sync");
        request.Headers.Add(PopulateEndpointOptions.SecretHeaderName, ApiFactory.PopulateSecret);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
