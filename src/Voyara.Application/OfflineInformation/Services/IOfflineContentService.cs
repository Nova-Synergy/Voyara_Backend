using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.OfflineInformation.Services;

/// <summary>A planned stop, as the package needs it.</summary>
/// <param name="DestinationId">Destination identifier.</param>
/// <param name="StartTime">Planned start; null when not set.</param>
/// <param name="EndTime">Planned end; null when not set.</param>
/// <param name="Transport">Transport mode name.</param>
public sealed record OfflineItineraryItemPlan(Guid DestinationId, TimeSpan? StartTime, TimeSpan? EndTime, string Transport);

/// <summary>A planned day, as the package needs it.</summary>
/// <param name="DayNumber">1-based day number.</param>
/// <param name="Date">Scheduled date; null when not scheduled.</param>
/// <param name="Items">Stops in order.</param>
public sealed record OfflineItineraryDayPlan(int DayNumber, DateOnly? Date, IReadOnlyList<OfflineItineraryItemPlan> Items);

/// <summary>Content that does not depend on a single destination.</summary>
/// <param name="SafetyGuides">Safety guides.</param>
/// <param name="EmbassyContacts">Embassy contacts.</param>
/// <param name="AwarenessArticles">Published awareness articles.</param>
public sealed record GeneralOfflineContent(
    IReadOnlyList<SafetyGuideResponse> SafetyGuides,
    IReadOnlyList<EmbassyContactResponse> EmbassyContacts,
    IReadOnlyList<OfflineAwarenessArticleResponse> AwarenessArticles);

/// <summary>Assembles offline content; the single place where filters and languages are applied.</summary>
public interface IOfflineContentService
{
    /// <summary>Maximum number of destinations in one package.</summary>
    public const int MaxDestinations = 50;

    /// <summary>
    /// Gets offline data of published destinations, in the requested order. Unknown and unpublished
    /// destinations are skipped.
    /// </summary>
    /// <param name="destinationIds">Requested destinations.</param>
    /// <param name="languages">Preferred languages, best first; null uses the default language.</param>
    /// <param name="filter">The validated filter.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<IReadOnlyList<DestinationOfflineDataResponse>> GetDestinationsAsync(
        IReadOnlyCollection<Guid> destinationIds,
        IReadOnlyList<string>? languages,
        ResolvedOfflineFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>Gets safety guides, embassy contacts and awareness articles that match the filter.</summary>
    /// <param name="filter">The validated filter.</param>
    /// <param name="defaultHostCountryCodes">Host countries used for embassies when the filter names none.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<GeneralOfflineContent> GetGeneralContentAsync(
        ResolvedOfflineFilter filter,
        IReadOnlyCollection<string> defaultHostCountryCodes,
        CancellationToken cancellationToken = default);

    /// <summary>Builds a package for destinations, optionally with the itinerary of a journey.</summary>
    /// <param name="destinationIds">Destinations to include (1 to <see cref="MaxDestinations"/>).</param>
    /// <param name="languages">Preferred languages, best first.</param>
    /// <param name="filter">The validated filter.</param>
    /// <param name="journeyId">The journey the package is for; null for a package of destinations.</param>
    /// <param name="itinerary">The journey's days; null for a package of destinations.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<Result<OfflinePackageResponse>> BuildPackageAsync(
        IReadOnlyList<Guid> destinationIds,
        IReadOnlyList<string>? languages,
        ResolvedOfflineFilter filter,
        Guid? journeyId,
        IReadOnlyList<OfflineItineraryDayPlan>? itinerary,
        CancellationToken cancellationToken = default);
}
