namespace FhrsAggregator.Infrastructure.ExternalApis;

public sealed class FhrsApiOptions
{
    public const string SectionName = "FhrsApi";

    public string BaseUrl { get; set; } = "https://api.ratings.food.gov.uk";
    public string ApiVersion { get; set; } = "2";
}
