using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Interfaces;

namespace FhrsAggregator.Application.ReferenceData;

public sealed record SyncReferenceDataCommand : ICommand<SyncReferenceDataResult>;

public sealed class SyncReferenceDataCommandHandler(
    IFhrsApiClient fhrsApiClient,
    ICountryRepository countryRepository,
    IRegionRepository regionRepository,
    ILocalAuthorityRepository authorityRepository,
    IBusinessTypeRepository businessTypeRepository,
    IScoreDescriptorRepository scoreDescriptorRepository)
    : ICommandHandler<SyncReferenceDataCommand, SyncReferenceDataResult>
{
    public async Task<SyncReferenceDataResult> HandleAsync(
        SyncReferenceDataCommand command,
        CancellationToken cancellationToken = default)
    {
        var countriesTask = fhrsApiClient.GetCountriesAsync(cancellationToken);
        var regionsTask = fhrsApiClient.GetRegionsAsync(cancellationToken);
        var authoritiesTask = fhrsApiClient.GetAuthoritiesAsync(cancellationToken);
        var businessTypesTask = fhrsApiClient.GetBusinessTypesAsync(cancellationToken);
        var scoreDescriptorsTask = fhrsApiClient.GetScoreDescriptorsAsync(cancellationToken);

        await Task.WhenAll(countriesTask, regionsTask, authoritiesTask, businessTypesTask, scoreDescriptorsTask);

        var countries = await countriesTask;
        var regions = await regionsTask;
        var authorities = await authoritiesTask;
        var businessTypes = await businessTypesTask;
        var scoreDescriptors = await scoreDescriptorsTask;

        await Task.WhenAll(
            countryRepository.UpsertManyAsync(countries, cancellationToken),
            regionRepository.UpsertManyAsync(regions, cancellationToken),
            authorityRepository.UpsertManyAsync(authorities, cancellationToken),
            businessTypeRepository.UpsertManyAsync(businessTypes, cancellationToken),
            scoreDescriptorRepository.UpsertManyAsync(scoreDescriptors, cancellationToken));

        return new SyncReferenceDataResult(
            Countries: countries.Count,
            Regions: regions.Count,
            Authorities: authorities.Count,
            BusinessTypes: businessTypes.Count,
            ScoreDescriptors: scoreDescriptors.Count);
    }
}
