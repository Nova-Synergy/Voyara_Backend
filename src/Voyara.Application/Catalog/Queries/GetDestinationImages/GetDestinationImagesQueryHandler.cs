using MediatR;
using Voyara.Application.DTOs;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Catalog.Queries.GetDestinationImages;

/// <summary>
/// Handles retrieving the ordered image gallery for a published destination.
/// </summary>
public sealed class GetDestinationImagesQueryHandler
    : IRequestHandler<GetDestinationImagesQuery, Result<IReadOnlyList<DestinationImageResponse>>>
{
    private readonly IDestinationRepository _destinationRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDestinationImagesQueryHandler"/> class.
    /// </summary>
    /// <param name="destinationRepository">The repository used to retrieve destination aggregates.</param>
    public GetDestinationImagesQueryHandler(
        IDestinationRepository destinationRepository)
    {
        _destinationRepository = destinationRepository;
    }

    /// <summary>
    /// Processes the <see cref="GetDestinationImagesQuery"/> to load a published destination
    /// within an active city and country and return its ordered gallery images.
    /// </summary>
    /// <param name="request">The query containing the destination identifier.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    /// A <see cref="Result{TValue}"/> containing a read-only list of <see cref="DestinationImageResponse"/>
    /// items ordered by sort order if found and active; otherwise, a not-found failure result.
    /// </returns>
    public async Task<Result<IReadOnlyList<DestinationImageResponse>>> Handle(
        GetDestinationImagesQuery request,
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
            return Result.Failure<IReadOnlyList<DestinationImageResponse>>(
                Error.NotFound(
                    "Destination.NotFound",
                    $"Destination '{request.DestinationId}' was not found."));
        }

        IReadOnlyList<DestinationImageResponse> images = destination.Images
            .OrderBy(image => image.SortOrder)
            .Select(image => new DestinationImageResponse(
                image.Id,
                image.Url,
                image.SortOrder,
                image.IsCover))
            .ToList();

        return Result.Success(images);
    }
}