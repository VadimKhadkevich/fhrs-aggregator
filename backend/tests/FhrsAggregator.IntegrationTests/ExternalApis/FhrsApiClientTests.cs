using System.Net;
using System.Text;
using FhrsAggregator.Infrastructure.ExternalApis;

namespace FhrsAggregator.IntegrationTests.ExternalApis;

public sealed class FhrsApiClientTests
{
    private static FhrsApiClient CreateClient(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        var httpClient = new HttpClient(new StubHttpMessageHandler(responder))
        {
            BaseAddress = new Uri("https://api.ratings.food.gov.uk")
        };
        return new FhrsApiClient(httpClient);
    }

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task GetCountriesAsync_ParsesCountries()
    {
        Uri? requestedUri = null;
        var client = CreateClient(req =>
        {
            requestedUri = req.RequestUri;
            return JsonResponse("""{"countries":[{"id":1,"name":"England"},{"id":3,"name":"Scotland"}]}""");
        });

        var countries = await client.GetCountriesAsync();

        Assert.Equal("https://api.ratings.food.gov.uk/Countries", requestedUri?.ToString());
        Assert.Equal(2, countries.Count);
        Assert.Equal((1, "England"), (countries[0].Id, countries[0].Name));
        Assert.Equal((3, "Scotland"), (countries[1].Id, countries[1].Name));
    }

    [Fact]
    public async Task GetRegionsAsync_ParsesRegions()
    {
        Uri? requestedUri = null;
        var client = CreateClient(req =>
        {
            requestedUri = req.RequestUri;
            return JsonResponse("""{"regions":[{"id":3,"name":"London","code":"LDN"}]}""");
        });

        var regions = await client.GetRegionsAsync();

        Assert.Equal("https://api.ratings.food.gov.uk/Regions", requestedUri?.ToString());
        var region = Assert.Single(regions);
        Assert.Equal((3, "London"), (region.Id, region.Name));
    }

    [Fact]
    public async Task GetAuthoritiesAsync_MapsFieldsAndResolvesCountryIdFromRegionAndScheme()
    {
        var client = CreateClient(_ => JsonResponse("""
        {
          "authorities": [
            { "LocalAuthorityId": 197, "LocalAuthorityIdCode": "760", "Name": "Aberdeen City", "RegionName": "Scotland", "EstablishmentCount": 2235, "SchemeType": 2 },
            { "LocalAuthorityId": 33,  "LocalAuthorityIdCode": "533", "Name": "Westminster",   "RegionName": "London", "EstablishmentCount": 8000, "SchemeType": 1 },
            { "LocalAuthorityId": 100, "LocalAuthorityIdCode": "801", "Name": "Belfast",       "RegionName": "Northern Ireland", "EstablishmentCount": 3000, "SchemeType": 1 },
            { "LocalAuthorityId": 200, "LocalAuthorityIdCode": "551", "Name": "Cardiff",       "RegionName": "Wales", "EstablishmentCount": 4000, "SchemeType": 1 },
            { "LocalAuthorityId": 999, "LocalAuthorityIdCode": "999", "Name": "Unknown",       "RegionName": "", "EstablishmentCount": 0, "SchemeType": 1 }
          ]
        }
        """));

        var authorities = await client.GetAuthoritiesAsync();

        Assert.Equal(5, authorities.Count);

        var aberdeen = authorities[0];
        Assert.Equal(197, aberdeen.Id);
        Assert.Equal("Aberdeen City", aberdeen.Name);
        Assert.Equal("Aberdeen City", aberdeen.AuthorityName);
        Assert.Equal("760", aberdeen.LocalAuthorityCode);
        Assert.Equal(2235, aberdeen.EstablishmentCount);
        Assert.Equal(3, aberdeen.CountryId);

        Assert.Equal(1, authorities[1].CountryId);
        Assert.Equal(2, authorities[2].CountryId);
        Assert.Equal(4, authorities[3].CountryId);
        Assert.Null(authorities[4].CountryId);
    }

    [Fact]
    public async Task GetBusinessTypesAsync_SkipsPseudoAllEntry()
    {
        var client = CreateClient(_ => JsonResponse("""
        {
          "businessTypes": [
            { "BusinessTypeId": -1, "BusinessTypeName": "All" },
            { "BusinessTypeId": 1, "BusinessTypeName": "Restaurant/Cafe/Canteen" },
            { "BusinessTypeId": 7843, "BusinessTypeName": "Pub/bar/nightclub" }
          ]
        }
        """));

        var types = await client.GetBusinessTypesAsync();

        Assert.Equal(2, types.Count);
        Assert.DoesNotContain(types, t => t.Id <= 0);
        Assert.Equal((1, "Restaurant/Cafe/Canteen"), (types[0].Id, types[0].Name));
        Assert.Equal((7843, "Pub/bar/nightclub"), (types[1].Id, types[1].Name));
    }

    [Fact]
    public async Task GetScoreDescriptorsAsync_ParsesAllDescriptors()
    {
        Uri? requestedUri = null;
        var client = CreateClient(req =>
        {
            requestedUri = req.RequestUri;
            return JsonResponse("""
            {
              "scoreDescriptors": [
                { "Id": 2, "ScoreCategory": "Confidence", "Score": 5, "Description": "Good" },
                { "Id": 7, "ScoreCategory": "Hygiene", "Score": 5, "Description": "Good" }
              ]
            }
            """);
        });

        var descriptors = await client.GetScoreDescriptorsAsync();

        Assert.Equal("https://api.ratings.food.gov.uk/ScoreDescriptors", requestedUri?.ToString());
        Assert.Equal(2, descriptors.Count);
        Assert.Equal((2, "Confidence", 5, "Good"), (descriptors[0].Id, descriptors[0].ScoreCategory, descriptors[0].Score, descriptors[0].Description));
        Assert.Equal((7, "Hygiene", 5, "Good"), (descriptors[1].Id, descriptors[1].ScoreCategory, descriptors[1].Score, descriptors[1].Description));
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}
