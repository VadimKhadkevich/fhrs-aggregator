using FhrsAggregator.Api.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace FhrsAggregator.UnitTests.Api;

public sealed class PopulateSecretFilterTests
{
    private static async Task<(bool NextCalled, object? Result)> InvokeAsync(
        string configuredSecret,
        params string[] headerValues)
    {
        var httpContext = new DefaultHttpContext();
        if (headerValues.Length > 0)
        {
            httpContext.Request.Headers[PopulateEndpointOptions.SecretHeaderName] = headerValues;
        }

        var filter = new PopulateSecretFilter(Options.Create(new PopulateEndpointOptions { Secret = configuredSecret }));
        var invocationContext = new DefaultEndpointFilterInvocationContext(httpContext);
        var nextCalled = false;

        var result = await filter.InvokeAsync(invocationContext, _ =>
        {
            nextCalled = true;
            return ValueTask.FromResult<object?>("ok");
        });

        return (nextCalled, result);
    }

    [Fact]
    public async Task MatchingSecret_CallsNext()
    {
        var (nextCalled, result) = await InvokeAsync("super-secret", "super-secret");

        Assert.True(nextCalled);
        Assert.Equal("ok", result);
    }

    [Theory]
    [InlineData("super-secret")]
    [InlineData("super-secret", "")]
    [InlineData("super-secret", "wrong-secret")]
    [InlineData("super-secret", "super-secret", "super-secret")]
    [InlineData("", "super-secret")]
    [InlineData("   ", "   ")]
    public async Task MissingWrongOrUnconfiguredSecret_Returns403(string configuredSecret, params string[] headerValues)
    {
        var (nextCalled, result) = await InvokeAsync(configuredSecret, headerValues);

        Assert.False(nextCalled);
        var problem = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.StatusCode);
    }
}
