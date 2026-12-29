using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FhrsAggregator.Api.Security;
using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Establishments;
using FhrsAggregator.Domain.Entities;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace FhrsAggregator.Api.Endpoints;

public static class EstablishmentEndpoints
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 200;

    // Keeps the number of skipped documents within int range.
    public const int MaxPageNumber = int.MaxValue / MaxPageSize;

    public static void MapEstablishmentEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/establishments").WithTags("Establishments");

        group.MapGet("", GetEstablishmentsAsync)
            .WithSummary("Get a page of establishments, optionally filtered")
            .ProducesValidationProblem();

        group.MapGet("/{id}", GetEstablishmentByIdAsync)
            .WithSummary("Get an establishment by id")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/populate", PopulateEstablishmentsAsync)
            .AddEndpointFilter<PopulateSecretFilter>()
            .WithMetadata(new PopulateEndpointMetadata())
            .DisableAntiforgery()
            .WithMetadata(new DisableRequestSizeLimitAttribute())
            .WithSummary("Populate establishments from an FHRS CSV file (requires X-Populate-Secret header)")
            .Accepts<IFormFile>("multipart/form-data", ["text/csv", "text/plain", "application/octet-stream"])
            .Produces<PopulateEstablishmentsResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    internal static ProblemHttpResult EstablishmentNotFound(int id) =>
        TypedResults.Problem($"Establishment {id} was not found.", statusCode: StatusCodes.Status404NotFound);

    private static async Task<Ok<PagedResult<Establishment>>> GetEstablishmentsAsync(
        IDispatcher dispatcher,
        CancellationToken ct,
        [Range(1, MaxPageNumber)] int pageNumber = 1,
        [Range(1, MaxPageSize)] int pageSize = DefaultPageSize,
        [Range(1, int.MaxValue)] int? countryId = null,
        [Range(1, int.MaxValue)] int? localAuthorityId = null,
        [Range(1, int.MaxValue)] int? businessTypeId = null) =>
        TypedResults.Ok(await dispatcher.QueryAsync(
            new GetEstablishmentsQuery(pageNumber, pageSize, countryId, localAuthorityId, businessTypeId), ct));

    private static async Task<Results<Ok<Establishment>, ProblemHttpResult>> GetEstablishmentByIdAsync(
        [Range(1, int.MaxValue), Description("Establishment id (FHRSID)")] int id,
        IDispatcher dispatcher,
        CancellationToken ct)
    {
        var establishment = await dispatcher.QueryAsync(new GetEstablishmentByIdQuery(id), ct);

        return establishment is null
            ? EstablishmentNotFound(id)
            : TypedResults.Ok(establishment);
    }

    private static async Task<Results<Ok<PopulateEstablishmentsResult>, ProblemHttpResult>> PopulateEstablishmentsAsync(
        HttpRequest request,
        IDispatcher dispatcher,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.ContentType)
            || !MediaTypeHeaderValue.TryParse(request.ContentType, out var mediaType))
        {
            return BadRequest("Request must include a multipart/form-data or text/csv Content-Type header.");
        }

        try
        {
            if (mediaType.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
            {
                var boundary = HeaderUtilities.RemoveQuotes(mediaType.Boundary).Value;
                if (string.IsNullOrWhiteSpace(boundary))
                {
                    return BadRequest("Multipart request is missing a boundary.");
                }

                var reader = new MultipartReader(boundary, request.Body);
                while (await reader.ReadNextSectionAsync(ct) is { } section)
                {
                    if (ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition)
                        && disposition.IsFileDisposition())
                    {
                        var result = await dispatcher.SendAsync(new PopulateEstablishmentsCommand(section.Body), ct);
                        return TypedResults.Ok(result);
                    }
                }

                return BadRequest("No CSV file was attached in the multipart request.");
            }

            if (mediaType.MediaType.Equals("text/csv", StringComparison.OrdinalIgnoreCase)
                || mediaType.MediaType.Equals("text/plain", StringComparison.OrdinalIgnoreCase)
                || mediaType.MediaType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase))
            {
                var result = await dispatcher.SendAsync(new PopulateEstablishmentsCommand(request.Body), ct);
                return TypedResults.Ok(result);
            }

            return BadRequest("Unsupported Content-Type. Expected multipart/form-data or text/csv.");
        }
        catch (Exception ex) when (ex is FormatException or InvalidDataException || (ex is IOException && !ct.IsCancellationRequested))
        {
            return BadRequest(ex.Message);
        }
    }

    private static ProblemHttpResult BadRequest(string detail) =>
        TypedResults.Problem(detail, statusCode: StatusCodes.Status400BadRequest);
}
