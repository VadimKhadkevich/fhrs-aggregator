using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace FhrsAggregator.Api.Security;

public sealed class PopulateSecretFilter(IOptions<PopulateEndpointOptions> options) : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var expected = options.Value.Secret;
        if (string.IsNullOrWhiteSpace(expected))
        {
            return Forbidden();
        }

        if (!context.HttpContext.Request.Headers.TryGetValue(PopulateEndpointOptions.SecretHeaderName, out var values)
            || values.Count != 1)
        {
            return Forbidden();
        }

        var provided = values[0];
        if (string.IsNullOrWhiteSpace(provided) || !SecretsMatch(expected, provided))
        {
            return Forbidden();
        }

        return next(context);
    }

    private static bool SecretsMatch(string expected, string provided)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var providedBytes = Encoding.UTF8.GetBytes(provided);

        return expectedBytes.Length == providedBytes.Length
            && CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }

    private static ValueTask<object?> Forbidden() =>
        ValueTask.FromResult<object?>(TypedResults.Problem(
            "Invalid or missing populate secret.",
            statusCode: StatusCodes.Status403Forbidden));
}
