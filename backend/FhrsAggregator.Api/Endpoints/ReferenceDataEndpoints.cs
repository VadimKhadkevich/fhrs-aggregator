using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FhrsAggregator.Application.Authorities;
using FhrsAggregator.Application.BusinessTypes;
using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Countries;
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
