using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Establishments;
using FhrsAggregator.Domain.Entities;
using Microsoft.AspNetCore.Http.HttpResults;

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
}
