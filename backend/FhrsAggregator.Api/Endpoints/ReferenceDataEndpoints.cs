using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FhrsAggregator.Api.Security;
using FhrsAggregator.Application.Authorities;
using FhrsAggregator.Application.BusinessTypes;
using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Countries;
using FhrsAggregator.Application.ReferenceData;
using FhrsAggregator.Application.Regions;
using FhrsAggregator.Application.ScoreDescriptors;
using FhrsAggregator.Domain.Entities;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FhrsAggregator.Api.Endpoints;

public static class ReferenceDataEndpoints
{
    public static void MapReferenceDataEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/regions", async (IDispatcher dispatcher, CancellationToken ct) =>
                TypedResults.Ok(await dispatcher.QueryAsync(new GetRegionsQuery(), ct)))
            .WithTags("Regions")
            .WithSummary("Get all regions");

        api.MapGet("/authorities", async (IDispatcher dispatcher, CancellationToken ct) =>
                TypedResults.Ok(await dispatcher.QueryAsync(new GetAuthoritiesQuery(), ct)))
            .WithTags("Authorities")
            .WithSummary("Get all local authorities");

        api.MapGet("/countries", async (IDispatcher dispatcher, CancellationToken ct) =>
                TypedResults.Ok(await dispatcher.QueryAsync(new GetCountriesQuery(), ct)))
            .WithTags("Countries")
            .WithSummary("Get all countries");

        api.MapGet("/businessTypes", async (IDispatcher dispatcher, CancellationToken ct) =>
                TypedResults.Ok(await dispatcher.QueryAsync(new GetBusinessTypesQuery(), ct)))
            .WithTags("BusinessTypes")
            .WithSummary("Get all business types");

        api.MapGet("/scoreDescriptors", GetScoreDescriptorsAsync)
            .WithTags("ScoreDescriptors")
            .WithSummary("Get the score descriptors matching an establishment's inspection scores")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapPost("/reference-data/sync", SyncReferenceDataAsync)
            .AddEndpointFilter<PopulateSecretFilter>()
            .WithMetadata(new PopulateEndpointMetadata())
            .WithTags("ReferenceData")
            .WithSummary("Sync reference data from FHRS API into MongoDB (requires X-Populate-Secret header)")
            .Produces<SyncReferenceDataResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status502BadGateway);
    }

    private static async Task<Results<Ok<SyncReferenceDataResult>, ProblemHttpResult>> SyncReferenceDataAsync(
        IDispatcher dispatcher,
        CancellationToken ct)
    {
        try
        {
            var result = await dispatcher.SendAsync(new SyncReferenceDataCommand(), ct);
            return TypedResults.Ok(result);
        }
        catch (HttpRequestException ex)
        {
            return TypedResults.Problem(
                $"Failed to fetch reference data from FHRS API: {ex.Message}",
                statusCode: StatusCodes.Status502BadGateway);
        }
    }

    private static async Task<Results<Ok<IReadOnlyList<ScoreDescriptor>>, ProblemHttpResult>> GetScoreDescriptorsAsync(
        [Range(1, int.MaxValue), Description("Establishment id (FHRSID)")] int establishmentId,
        IDispatcher dispatcher,
        CancellationToken ct)
    {
        var descriptors = await dispatcher.QueryAsync(
            new GetScoreDescriptorsByEstablishmentIdQuery(establishmentId), ct);

        return descriptors is null
            ? EstablishmentEndpoints.EstablishmentNotFound(establishmentId)
            : TypedResults.Ok(descriptors);
    }
}
