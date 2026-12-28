using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
            "/api/scoreDescriptors", "/api/establishments", "/api/establishments/{id}"
        ];
        Assert.All(expected, path => Assert.True(paths.TryGetProperty(path, out _), path));

        var pageSize = paths.GetProperty("/api/establishments").GetProperty("get").GetProperty("parameters")
            .EnumerateArray().Single(p => p.GetProperty("name").GetString() == "pageSize");
        Assert.Equal(200, pageSize.GetProperty("schema").GetProperty("maximum").GetInt32());

        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/swagger/index.html")).StatusCode);
    }
}
