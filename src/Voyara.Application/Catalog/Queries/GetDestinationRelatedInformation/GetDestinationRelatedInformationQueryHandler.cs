using MediatR;
using Voyara.Application.DTOs;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Catalog.Queries.GetDestinationRelatedInformation;

/// <summary>
/// Handles retrieving related information—such as category, city, opening hours,
/// opening exceptions, and ticket pricing—for a published destination.
/// </summary>
public sealed class GetDestinationRelatedInformationQueryHandler
    : IRequestHandler<GetDestinationRelatedInformationQuery, Result<DestinationRelatedInformationResponse>>
{
    private readonly IDestinationRepository _destinationRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDestinationRelatedInformationQueryHandler"/> class.
    /// </summary>
    /// <param name="destinationRepository">The repository used to retrieve destination aggregates.</param>
    public GetDestinationRelatedInformationQueryHandler(
        IDestinationRepository destinationRepository)
    {
        _destinationRepository = destinationRepository;
    }

    /// <summary>
    /// Processes the <see cref="GetDestinationRelatedInformationQuery"/> to load a published
    /// destination within an active city and country and map its related details.
    /// </summary>
    /// <param name="request">The query containing the destination identifier.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    /// A <see cref="Result{TValue}"/> containing a <see cref="DestinationRelatedInformationResponse"/>
    /// if found and active; otherwise, a not-found failure result.
    /// </returns>
    public async Task<Result<DestinationRelatedInformationResponse>> Handle(
        GetDestinationRelatedInformationQuery request,
        CancellationToken cancellationToken)
    {
        var destination = await _destinationRepository.GetByIdAsync(
            request.DestinationId,
            cancellationToken);

        if (destination is null ||
            destination.Status != DestinationStatus.Published ||
            !destination.City.IsActive ||
            !destination.City.Country.IsActive)
        {
            return Result.Failure<DestinationRelatedInformationResponse>(
                Error.NotFound(
                    "Destination.NotFound",
                    $"Destination '{request.DestinationId}' was not found."));
        }

        var category = destination.Category;
        var city = destination.City;
        var country = city.Country;

        var response = new DestinationRelatedInformationResponse(
            destination.Id,
            destination.EstimatedVisitMinutes,
            destination.AverageRating,
            destination.ReviewCount,
            new DestinationCategoryResponse(
                category.Id,
                category.Code,
                category.Icon),
            new DestinationCityResponse(
                city.Id,
                city.Latitude,
                city.Longitude,
                city.CountryId,
                country.IsoCode,
                country.DefaultCurrency,
                country.TimeZone),
            destination.OpeningHours
                .OrderBy(hour => hour.Day)
                .Select(hour => new DestinationOpeningHourResponse(
                    hour.Day,
                    hour.OpensAt,
                    hour.ClosesAt,
                    hour.IsClosed))
                .ToList(),
            destination.OpeningExceptions
                .OrderBy(exception => exception.Date)
                .Select(exception => new DestinationOpeningExceptionResponse(
                    exception.Date,
                    exception.IsClosed,
                    exception.Reason))
                .ToList(),
            destination.TicketPrices
                .OrderBy(ticket => ticket.VisitorType)
                .Select(ticket => new DestinationTicketPriceResponse(
                    ticket.VisitorType,
                    ticket.Price.Amount,
                    ticket.Price.Currency,
                    ticket.Notes))
                .ToList());

        return Result.Success(response);
    }
}