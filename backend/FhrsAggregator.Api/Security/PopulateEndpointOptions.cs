namespace FhrsAggregator.Api.Security;

public sealed class PopulateEndpointOptions
{
    public const string SectionName = "PopulateEndpoint";
    public const string SecretHeaderName = "X-Populate-Secret";

    public string Secret { get; set; } = string.Empty;
}
