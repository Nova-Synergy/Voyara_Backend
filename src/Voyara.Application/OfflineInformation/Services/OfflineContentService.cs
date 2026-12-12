
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs;
using Voyara.Application.Localization.Services;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Entities.Transportation;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Culture_Rules;
using Voyara.Domain.Repositories.LocalInfo;
using Voyara.Domain.Repositories.Transportation;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.OfflineInformation.Services;

/// <summary>
/// Reads the catalog, rules, transport and local information and shapes them for offline use.
/// </summary>
public sealed class OfflineContentService : IOfflineContentService
{
    private readonly IDestinationRepository _destinations;
    private readonly ILocalRuleRepository _rules;
    private readonly ICityTransportRepository _cityTransports;
    private readonly ITransportTypeRepository _transportTypes;
    private readonly ISafetyGuideRepository _safetyGuides;
    private readonly IEmbassyContactRepository _embassies;
    private readonly IAwarenessArticleRepository _articles;
    private readonly IDateTime _clock;

    /// <summary>Creates the service.</summary>
    public OfflineContentService(
        IDestinationRepository destinations,
        ILocalRuleRepository rules,
        ICityTransportRepository cityTransports,
        ITransportTypeRepository transportTypes,
        ISafetyGuideRepository safetyGuides,
        IEmbassyContactRepository embassies,
        IAwarenessArticleRepository articles,
        IDateTime clock)
    {
        _destinations = destinations;
        _rules = rules;
        _cityTransports = cityTransports;
        _transportTypes = transportTypes;
        _safetyGuides = safetyGuides;
        _embassies = embassies;
        _articles = articles;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DestinationOfflineDataResponse>> GetDestinationsAsync(
        IReadOnlyCollection<Guid> destinationIds,
        IReadOnlyList<string>? languages,
        ResolvedOfflineFilter filter,
        CancellationToken cancellationToken = default)
    {
        var ids = destinationIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
            return [];

        // Only published destinations are public; drafts and archived ones are never packaged.
        var loaded = (await _destinations.GetByIdsAsync(ids, cancellationToken))
            .Where(d => d.Status == DestinationStatus.Published)
            .ToDictionary(d => d.Id);

        var destinations = ids
            .Where(loaded.ContainsKey)
            .Select(id => loaded[id])
            .ToList();

        if (destinations.Count == 0)
            return [];

        var rulesByDestination = await LoadRulesAsync(
            destinations, languages, filter, cancellationToken);

        var transportByDestination = await LoadTransportAsync(
            destinations, filter, cancellationToken);

        return destinations
            .Select(d => ToResponse(
                d,
                languages,
                rulesByDestination.GetValueOrDefault(d.Id) ?? [],
                transportByDestination.GetValueOrDefault(d.Id) ?? []))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<GeneralOfflineContent> GetGeneralContentAsync(
        ResolvedOfflineFilter filter,
        IReadOnlyCollection<string> defaultHostCountryCodes,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<SafetyGuideResponse> guides = [];

        if (filter.Includes(OfflineSections.SafetyGuides))
        {
            guides = (await _safetyGuides.ListAsync(cancellationToken))
                .Select(g => new SafetyGuideResponse(g.Id, g.Title, g.Steps.ToList()))
                .ToList();
        }

        IReadOnlyList<EmbassyContactResponse> embassies = [];

        if (filter.Includes(OfflineSections.EmbassyContacts))
        {
            IReadOnlyCollection<string> hosts = filter.HostCountryCode is { } host
                ? [host]
                : defaultHostCountryCodes;

            embassies = (await _embassies.ListAsync(
                    hosts, filter.NationalityCode, cancellationToken))
                .Select(e => new EmbassyContactResponse(
                    e.Id,
                    e.Name,
                    e.HostCountryCode,
                    e.RepresentedNationalityCode,
                    e.PhoneNumber,
                    e.Address))
                .ToList();
        }

        IReadOnlyList<OfflineAwarenessArticleResponse> articles = [];

        if (filter.Includes(OfflineSections.AwarenessArticles))
        {
            articles = (await _articles.ListPublishedAsync(
                    filter.ArticleTopic, cancellationToken))
                .Select(a => new OfflineAwarenessArticleResponse(
                    a.Id,
                    a.Title,
                    a.Body,
                    a.Topic,
                    a.Source,
                    a.LastReviewedAt))
                .ToList();
        }

        return new GeneralOfflineContent(guides, embassies, articles);
    }

    /// <inheritdoc />
    public async Task<Result<OfflinePackageResponse>> BuildPackageAsync(
        IReadOnlyList<Guid> destinationIds,
        IReadOnlyList<string>? languages,
        ResolvedOfflineFilter filter,
        Guid? journeyId,
        IReadOnlyList<OfflineItineraryDayPlan>? itinerary,
        CancellationToken cancellationToken = default)
    {
        var requested = destinationIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (requested.Count == 0)
            return Result.Failure<OfflinePackageResponse>(OfflineErrors.NoDestinations);

        if (requested.Count > IOfflineContentService.MaxDestinations)
        {
            return Result.Failure<OfflinePackageResponse>(
                OfflineErrors.TooManyDestinations(IOfflineContentService.MaxDestinations));
        }

        var destinations = await GetDestinationsAsync(
            requested, languages, filter, cancellationToken);

        if (destinations.Count == 0)
            return Result.Failure<OfflinePackageResponse>(
                OfflineErrors.NoPublishedDestinations);

        var hostCountries = destinations
            .Select(d => d.CountryCode)
            .OfType<string>()
            .Distinct()
            .ToList();

        var general = await GetGeneralContentAsync(
            filter, hostCountries, cancellationToken);

        var names = destinations.ToDictionary(d => d.Id, d => d.Name);

        var days = itinerary?
            .Select(day => new OfflineItineraryDayResponse(
                day.DayNumber,
                day.Date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                day.Items
                    .Select(i => new OfflineItineraryItemResponse(
                        i.DestinationId,
                        names.GetValueOrDefault(i.DestinationId),
                        FormatTime(i.StartTime),
                        FormatTime(i.EndTime),
                        i.Transport))
                    .ToList()))
            .ToList();

        // CA1826: Use direct indexing instead of FirstOrDefault on an indexable collection.
        var normalizedLanguages = LanguagePreferences.Normalize(languages);

        var manifest = new OfflinePackageManifestResponse(
            journeyId,
            _clock.UtcNow,
            normalizedLanguages.Count > 0
                ? normalizedLanguages[0]
                : LanguagePreferences.DefaultCode,
            OfflineSectionNames.ToNames(filter.Sections),
            destinations.Count,
            requested.Where(id => !names.ContainsKey(id)).ToList(),
            ComputeHash(filter, destinations, general, days));

        return new OfflinePackageResponse(
            manifest,
            destinations,
            general.SafetyGuides,
            general.EmbassyContacts,
            general.AwarenessArticles,
            days);
    }

    private async Task<Dictionary<Guid, List<OfflineRuleResponse>>> LoadRulesAsync(
        IReadOnlyList<Destination> destinations,
        IReadOnlyList<string>? languages,
        ResolvedOfflineFilter filter,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, List<OfflineRuleResponse>>();

        if (!filter.Includes(OfflineSections.Rules))
            return result;

        var scopes = destinations
            .Select(d => RuleScope.ForDestination(d.Id))
            .Where(s => s.IsSuccess)
            .Select(s => s.Value)
            .ToList();

        var rules = await _rules.ListByScopesAsync(scopes, cancellationToken);

        foreach (var rule in rules)
        {
            if (filter.OfficialRulesOnly && !rule.IsOfficial)
                continue;

            if (filter.RuleTypes is not null && !filter.RuleTypes.Contains(rule.Type))
                continue;

            if (!Guid.TryParse(rule.Scope.TargetId, out var destinationId))
                continue;

            result.TryAdd(destinationId, []);
            result[destinationId].Add(ToRuleResponse(rule, languages));
        }

        return result;
    }

    private async Task<Dictionary<Guid, List<OfflineTransportResponse>>> LoadTransportAsync(
        IReadOnlyList<Destination> destinations,
        ResolvedOfflineFilter filter,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, List<OfflineTransportResponse>>();

        if (!filter.Includes(OfflineSections.Transportation))
            return result;

        var ids = destinations.Select(d => d.Id).ToList();

        var transports = await _cityTransports.ListByDestinationIdsAsync(
            ids, cancellationToken);

        if (transports.Count == 0)
            return result;

        var types = (await _transportTypes.ListAsync(cancellationToken))
            .ToDictionary(t => t.Id);

        foreach (var transport in transports)
        {
            var response = ToTransportResponse(
                transport,
                types.GetValueOrDefault(transport.TransportTypeId));

            foreach (var link in transport.Destinations.Where(
                         l => ids.Contains(l.DestinationId)))
            {
                result.TryAdd(link.DestinationId, []);
                result[link.DestinationId].Add(response);
            }
        }

        return result;
    }

    private static DestinationOfflineDataResponse ToResponse(
        Destination destination,
        IReadOnlyList<string>? languages,
        IReadOnlyList<OfflineRuleResponse> rules,
        IReadOnlyList<OfflineTransportResponse> transportation)
    {
        var translation = DestinationTranslationSelector.Select(
            destination, languages);

        return new DestinationOfflineDataResponse(
            destination.Id,
            translation.Name,
            translation.Description,
            translation.CultureNotes,
            translation.LanguageCode,
            destination.Location.Latitude,
            destination.Location.Longitude,
            destination.Category.Code,
            destination.City?.Country?.IsoCode,
            destination.EstimatedVisitMinutes,
            destination.AverageRating,
            destination.ReviewCount,
            destination.Images
                .OrderByDescending(i => i.IsCover)
                .ThenBy(i => i.SortOrder)
                .Select(i => new OfflineImageResponse(i.Url, i.IsCover))
                .ToList(),
            destination.OpeningHours
                .OrderBy(h => ((int)h.Day + 6) % 7)
                .Select(h => new OfflineOpeningHourResponse(
                    h.Day.ToString(),
                    h.IsClosed ? null : FormatTime(h.OpensAt),
                    h.IsClosed ? null : FormatTime(h.ClosesAt),
                    h.IsClosed))
                .ToList(),
            destination.OpeningExceptions
                .OrderBy(e => e.Date)
                .Select(e => new OfflineClosureResponse(
                    e.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    e.IsClosed,
                    e.Reason))
                .ToList(),
            destination.TicketPrices
                .OrderBy(t => t.VisitorType)
                .Select(t => new OfflineTicketPriceResponse(
                    t.VisitorType.ToString(),
                    t.Price.Amount,
                    t.Price.Currency,
                    t.Notes))
                .ToList(),
            rules,
            transportation);
    }

    private static OfflineRuleResponse ToRuleResponse(
        LocalRule rule,
        IReadOnlyList<string>? languages)
    {
        var translation = SelectRuleTranslation(rule, languages);

        return new OfflineRuleResponse(
            rule.Id,
            rule.Type.ToString(),
            translation.Title,
            translation.Content,
            translation.LanguageCode,
            rule.IsOfficial,
            rule.Source,
            rule.LastReviewedAt);
    }

    private static LocalRuleTranslation SelectRuleTranslation(
        LocalRule rule,
        IReadOnlyList<string>? languages)
    {
        foreach (var code in LanguagePreferences.Expand(languages)
                     .Append(LanguagePreferences.DefaultCode))
        {
            var match = rule.Translations.FirstOrDefault(
                t => string.Equals(
                    t.LanguageCode,
                    code,
                    StringComparison.OrdinalIgnoreCase));

            if (match is not null)
                return match;
        }

        return rule.Translations
            .OrderBy(t => t.LanguageCode, StringComparer.OrdinalIgnoreCase)
            .First();
    }

    private static OfflineTransportResponse ToTransportResponse(
        CityTransport transport,
        TransportType? type)
        => new(
            transport.Id,
            type?.Code ?? string.Empty,
            type?.Name ?? string.Empty,
            transport.Description,
            transport.ApproxCost,
            transport.Currency,
            transport.OperatingHours,
            transport.SafetyInfo,
            transport.Routes
                .Select(r => new OfflineRouteResponse(
                    r.Name,
                    r.Description,
                    r.Fare,
                    r.Stations
                        .Select(s => new OfflineStationResponse(
                            s.Name,
                            s.Location.Latitude,
                            s.Location.Longitude))
                        .ToList()))
                .ToList());

    private static string ComputeHash(
        ResolvedOfflineFilter filter,
        IReadOnlyList<DestinationOfflineDataResponse> destinations,
        GeneralOfflineContent general,
        IReadOnlyList<OfflineItineraryDayResponse>? itinerary)
    {
        var json = JsonSerializer.Serialize(new
        {
            sections = OfflineSectionNames.ToNames(filter.Sections),
            destinations,
            general.SafetyGuides,
            general.EmbassyContacts,
            general.AwarenessArticles,
            itinerary
        });

        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant();
    }

    private static string? FormatTime(TimeSpan? time)
        => time is { } value
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"{(int)value.TotalHours:D2}:{value.Minutes:D2}")
            : null;
}
