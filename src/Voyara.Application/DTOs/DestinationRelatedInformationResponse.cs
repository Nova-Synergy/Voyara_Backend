
using Voyara.Domain.Enums;

namespace Voyara.Application.DTOs;

/// <summary>
/// Related information used when displaying a published destination.
/// </summary>
public sealed record DestinationRelatedInformationResponse(
    Guid DestinationId,
    int EstimatedVisitMinutes,
    double AverageRating,
    int ReviewCount,
    DestinationCategoryResponse Category,
    DestinationCityResponse City,
    IReadOnlyList<DestinationOpeningHourResponse> OpeningHours,
    IReadOnlyList<DestinationOpeningExceptionResponse> OpeningExceptions,
    IReadOnlyList<DestinationTicketPriceResponse> TicketPrices);

/// <summary>Category information for a destination.</summary>
public sealed record DestinationCategoryResponse(
    Guid Id,
    string Code,
    string? Icon);

/// <summary>Geographic information for a destination's city.</summary>
public sealed record DestinationCityResponse(
    Guid Id,
    double Latitude,
    double Longitude,
    int CountryId,
    string CountryIsoCode,
    string DefaultCurrency,
    string TimeZone);

/// <summary>Regular weekly opening hours.</summary>
public sealed record DestinationOpeningHourResponse(
    DayOfWeek Day,
    TimeSpan OpensAt,
    TimeSpan ClosesAt,
    bool IsClosed);

/// <summary>Date-specific opening hours override.</summary>
public sealed record DestinationOpeningExceptionResponse(
    DateOnly Date,
    bool IsClosed,
    string Reason);

/// <summary>Ticket price for a visitor type.</summary>
public sealed record DestinationTicketPriceResponse(
    VisitorType VisitorType,
    decimal Amount,
    string Currency,
    string Notes);
