using Microsoft.AspNetCore.Diagnostics;

namespace FhrsAggregator.Api.Validation;

/// <summary>Turns parameter binding failures (missing or non-integer values) into a 400 problem response.</summary>
public sealed class BadRequestExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        // IProblemDetailsService writes nothing when the Accept header excludes JSON.
        await TypedResults.Problem(badRequest.Message, statusCode: badRequest.StatusCode)
            .ExecuteAsync(httpContext);
        return true;
    }
}
