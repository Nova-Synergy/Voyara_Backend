using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Catalog.Map;
using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Catalog.Queries.GetDestinationCoordinates;

/// <summary>Handles coordinate lookups.</summary>
public sealed class GetDestinationCoordinatesQueryHandler
    : IRequestHandler<GetDestinationCoordinatesQuery, Result<DestinationCoordinatesResponse>>
{
    private readonly IDestinationMapReader _reader;

    /// <summary>Creates the handler.</summary>
    public GetDestinationCoordinatesQueryHandler(IDestinationMapReader reader) => _reader = reader;

    /// <inheritdoc />
    public async Task<Result<DestinationCoordinatesResponse>> Handle(
        GetDestinationCoordinatesQuery request,
        CancellationToken cancellationToken)
    {
        var destination = await _reader.GetPublishedByIdAsync(request.DestinationId, cancellationToken);
        if (destination is null)
        {
            return Result.Failure<DestinationCoordinatesResponse>(Error.NotFound(
                "Destination.NotFound", $"Destination '{request.DestinationId}' was not found."));
        }

        return new DestinationCoordinatesResponse(
            destination.Id,
            MapNames.Resolve(destination.Names, request.Language),
            destination.Latitude,
            destination.Longitude,
            destination.CityId,
            destination.CategoryId);
    }
}
