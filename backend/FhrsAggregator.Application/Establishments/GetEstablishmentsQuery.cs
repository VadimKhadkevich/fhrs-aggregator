using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Establishments;

public sealed record GetEstablishmentsQuery(
    int PageNumber,
    int PageSize,
    int? CountryId = null,
    int? LocalAuthorityId = null,
    int? BusinessTypeId = null) : IQuery<PagedResult<Establishment>>;

public sealed class GetEstablishmentsQueryHandler(
    IEstablishmentRepository establishments,
    ILocalAuthorityRepository authorities)
    : IQueryHandler<GetEstablishmentsQuery, PagedResult<Establishment>>
{
    public async Task<PagedResult<Establishment>> HandleAsync(
        GetEstablishmentsQuery query,
        CancellationToken cancellationToken = default)
    {
        var authorityCodes = await ResolveAuthorityCodesAsync(query, cancellationToken);
        if (authorityCodes is { Count: 0 })
        {
            return new PagedResult<Establishment>([], 0, query.PageNumber, query.PageSize);
        }

        return await establishments.SearchAsync(
            new EstablishmentFilter
            {
                BusinessTypeId = query.BusinessTypeId,
                LocalAuthorityCodes = authorityCodes,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            },
            cancellationToken);
    }

    // Establishments reference their authority only by code. Null means no authority restriction.
    private async Task<IReadOnlyCollection<string>?> ResolveAuthorityCodesAsync(
        GetEstablishmentsQuery query,
        CancellationToken cancellationToken)
    {
        if (query.LocalAuthorityId is { } authorityId)
        {
            var authority = await authorities.GetByIdAsync(authorityId, cancellationToken);
            var matches = authority is not null
                && (query.CountryId is null || authority.CountryId == query.CountryId);

            return matches ? [authority!.LocalAuthorityCode] : [];
        }

        if (query.CountryId is { } countryId)
        {
            var countryAuthorities = await authorities.GetByCountryIdAsync(countryId, cancellationToken);
            return countryAuthorities.Select(a => a.LocalAuthorityCode).ToList();
        }

        return null;
    }
}
