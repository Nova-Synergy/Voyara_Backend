namespace Voyara.Application.DTOs;

/// <summary>A destination image.</summary>
/// <param name="Url">Image address; a client that wants it offline must download it.</param>
/// <param name="IsCover">True for the cover image.</param>
public sealed record OfflineImageResponse(string Url, bool IsCover);

/// <summary>Opening hours of one weekday.</summary>
/// <param name="Day">Weekday name.</param>
/// <param name="OpensAt">Opening time as HH:mm; null when closed.</param>
/// <param name="ClosesAt">Closing time as HH:mm; null when closed.</param>
/// <param name="IsClosed">True when the destination is closed that day.</param>
public sealed record OfflineOpeningHourResponse(string Day, string? OpensAt, string? ClosesAt, bool IsClosed);

/// <summary>A date on which the normal opening hours do not apply.</summary>
/// <param name="Date">The date as yyyy-MM-dd.</param>
/// <param name="IsClosed">True when closed that day.</param>
/// <param name="Reason">Why the hours differ.</param>
public sealed record OfflineClosureResponse(string Date, bool IsClosed, string Reason);

/// <summary>A ticket price.</summary>
/// <param name="VisitorType">Kind of visitor the price applies to.</param>
/// <param name="Amount">Price amount.</param>
/// <param name="Currency">ISO 4217 currency of the price.</param>
/// <param name="Notes">Extra information.</param>
public sealed record OfflineTicketPriceResponse(string VisitorType, decimal Amount, string Currency, string Notes);

/// <summary>A local rule in one language.</summary>
/// <param name="Id">Rule identifier.</param>
/// <param name="Type">Rule type.</param>
/// <param name="Title">Rule title.</param>
/// <param name="Content">Rule text.</param>
/// <param name="LanguageCode">Language of the title and text (may differ from the requested one).</param>
/// <param name="IsOfficial">True for rules backed by an official source.</param>
/// <param name="Source">Where the rule comes from.</param>
/// <param name="LastReviewedAt">When the rule was last reviewed.</param>
public sealed record OfflineRuleResponse(
    Guid Id,
    string Type,
    string Title,
    string Content,
    string LanguageCode,
    bool IsOfficial,
    string Source,
    DateTimeOffset LastReviewedAt);

/// <summary>A station of a transport route.</summary>
/// <param name="Name">Station name.</param>
/// <param name="Latitude">Latitude in degrees.</param>
/// <param name="Longitude">Longitude in degrees.</param>
public sealed record OfflineStationResponse(string Name, double Latitude, double Longitude);

/// <summary>A transport route.</summary>
/// <param name="Name">Route name.</param>
/// <param name="Description">Route description.</param>
/// <param name="Fare">Fare in the transport's currency; null when unknown.</param>
/// <param name="Stations">Stations in route order.</param>
public sealed record OfflineRouteResponse(
    string Name,
    string Description,
    decimal? Fare,
    IReadOnlyList<OfflineStationResponse> Stations);

/// <summary>City transport that reaches a destination.</summary>
/// <param name="Id">City transport identifier.</param>
/// <param name="TypeCode">Transport type code.</param>
/// <param name="TypeName">Transport type name.</param>
/// <param name="Description">What the transport is.</param>
/// <param name="ApproxCost">Approximate cost.</param>
/// <param name="Currency">ISO 4217 currency of the costs.</param>
/// <param name="OperatingHours">When the transport runs.</param>
/// <param name="SafetyInfo">Safety advice.</param>
/// <param name="Routes">Known routes.</param>
public sealed record OfflineTransportResponse(
    Guid Id,
    string TypeCode,
    string TypeName,
    string Description,
    decimal ApproxCost,
    string Currency,
    string OperatingHours,
    string SafetyInfo,
    IReadOnlyList<OfflineRouteResponse> Routes);

/// <summary>Everything needed to use one destination without a connection.</summary>
/// <param name="Id">Destination identifier.</param>
/// <param name="Name">Name in <paramref name="LanguageCode"/>.</param>
/// <param name="Description">Description in <paramref name="LanguageCode"/>.</param>
/// <param name="CultureNotes">Cultural tips in <paramref name="LanguageCode"/>.</param>
/// <param name="LanguageCode">Language of the translated fields (may differ from the requested one).</param>
/// <param name="Latitude">Latitude in degrees.</param>
/// <param name="Longitude">Longitude in degrees.</param>
/// <param name="CategoryCode">Category code.</param>
/// <param name="CountryCode">ISO 3166-1 alpha-2 code of the country; null when unknown.</param>
/// <param name="EstimatedVisitMinutes">Typical visit length in minutes.</param>
/// <param name="AverageRating">Average rating from 0 to 5.</param>
/// <param name="ReviewCount">Number of reviews.</param>
/// <param name="Images">Images, cover first.</param>
/// <param name="OpeningHours">Weekly opening hours.</param>
/// <param name="Closures">Dates with different hours.</param>
/// <param name="TicketPrices">Ticket prices.</param>
/// <param name="Rules">Local rules for this destination (empty when the section is not requested).</param>
/// <param name="Transportation">Transport that reaches it (empty when the section is not requested).</param>
public sealed record DestinationOfflineDataResponse(
    Guid Id,
    string Name,
    string? Description,
    string? CultureNotes,
    string LanguageCode,
    double Latitude,
    double Longitude,
    string CategoryCode,
    string? CountryCode,
    int EstimatedVisitMinutes,
    double AverageRating,
    int ReviewCount,
    IReadOnlyList<OfflineImageResponse> Images,
    IReadOnlyList<OfflineOpeningHourResponse> OpeningHours,
    IReadOnlyList<OfflineClosureResponse> Closures,
    IReadOnlyList<OfflineTicketPriceResponse> TicketPrices,
    IReadOnlyList<OfflineRuleResponse> Rules,
    IReadOnlyList<OfflineTransportResponse> Transportation);

/// <summary>A safety guide.</summary>
/// <param name="Id">Guide identifier.</param>
/// <param name="Title">Guide title.</param>
/// <param name="Steps">Steps in order.</param>
public sealed record SafetyGuideResponse(Guid Id, string Title, IReadOnlyList<string> Steps);

/// <summary>An embassy contact.</summary>
/// <param name="Id">Contact identifier.</param>
/// <param name="Name">Embassy name.</param>
/// <param name="HostCountryCode">Country the embassy is in.</param>
/// <param name="RepresentedNationalityCode">Nationality the embassy serves.</param>
/// <param name="PhoneNumber">Phone number.</param>
/// <param name="Address">Street address; null when unknown.</param>
public sealed record EmbassyContactResponse(
    Guid Id,
    string Name,
    string HostCountryCode,
    string RepresentedNationalityCode,
    string PhoneNumber,
    string? Address);

/// <summary>A published awareness article.</summary>
/// <param name="Id">Article identifier.</param>
/// <param name="Title">Article title.</param>
/// <param name="Body">Article text.</param>
/// <param name="Topic">Article topic.</param>
/// <param name="Source">Where the article comes from.</param>
/// <param name="LastReviewedAt">When the article was last reviewed.</param>
public sealed record OfflineAwarenessArticleResponse(
    Guid Id,
    string Title,
    string Body,
    string Topic,
    string Source,
    DateTimeOffset? LastReviewedAt);

/// <summary>General offline information that does not depend on a destination.</summary>
/// <param name="GeneratedAt">When the information was assembled.</param>
/// <param name="Sections">The sections that were included.</param>
/// <param name="SafetyGuides">Safety guides.</param>
/// <param name="EmbassyContacts">Embassy contacts.</param>
/// <param name="AwarenessArticles">Published awareness articles.</param>
public sealed record OfflineInformationResponse(
    DateTimeOffset GeneratedAt,
    IReadOnlyList<string> Sections,
    IReadOnlyList<SafetyGuideResponse> SafetyGuides,
    IReadOnlyList<EmbassyContactResponse> EmbassyContacts,
    IReadOnlyList<OfflineAwarenessArticleResponse> AwarenessArticles);

/// <summary>A stop in the itinerary of a package.</summary>
/// <param name="DestinationId">Destination identifier.</param>
/// <param name="DestinationName">Destination name; null when the destination is not in the package.</param>
/// <param name="StartTime">Planned start as HH:mm; null when not set.</param>
/// <param name="EndTime">Planned end as HH:mm; null when not set.</param>
/// <param name="Transport">Transport mode used to reach the stop.</param>
public sealed record OfflineItineraryItemResponse(
    Guid DestinationId,
    string? DestinationName,
    string? StartTime,
    string? EndTime,
    string Transport);

/// <summary>A day of the itinerary of a package.</summary>
/// <param name="DayNumber">1-based day number.</param>
/// <param name="Date">Date as yyyy-MM-dd; null when not scheduled.</param>
/// <param name="Items">Stops in order.</param>
public sealed record OfflineItineraryDayResponse(
    int DayNumber,
    string? Date,
    IReadOnlyList<OfflineItineraryItemResponse> Items);

/// <summary>Describes a package so a client can decide whether its copy is still current.</summary>
/// <param name="JourneyId">The journey the package was generated for; null for a package of destinations.</param>
/// <param name="GeneratedAt">When the package was generated.</param>
/// <param name="Language">The requested primary language; each destination reports the language it really used.</param>
/// <param name="Sections">The sections that were included.</param>
/// <param name="DestinationCount">Number of destinations in the package.</param>
/// <param name="SkippedDestinationIds">Requested destinations that do not exist or are not published.</param>
/// <param name="ContentHash">SHA-256 of the content (lower-case hex); equal hashes mean equal content.</param>
public sealed record OfflinePackageManifestResponse(
    Guid? JourneyId,
    DateTimeOffset GeneratedAt,
    string Language,
    IReadOnlyList<string> Sections,
    int DestinationCount,
    IReadOnlyList<Guid> SkippedDestinationIds,
    string ContentHash);

/// <summary>A complete offline travel package.</summary>
/// <param name="Manifest">Package description.</param>
/// <param name="Destinations">Destination data.</param>
/// <param name="SafetyGuides">Safety guides.</param>
/// <param name="EmbassyContacts">Embassy contacts for the destinations' countries.</param>
/// <param name="AwarenessArticles">Published awareness articles.</param>
/// <param name="Itinerary">The journey's days; null for a package of destinations.</param>
public sealed record OfflinePackageResponse(
    OfflinePackageManifestResponse Manifest,
    IReadOnlyList<DestinationOfflineDataResponse> Destinations,
    IReadOnlyList<SafetyGuideResponse> SafetyGuides,
    IReadOnlyList<EmbassyContactResponse> EmbassyContacts,
    IReadOnlyList<OfflineAwarenessArticleResponse> AwarenessArticles,
    IReadOnlyList<OfflineItineraryDayResponse>? Itinerary);
