
using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs;
using Voyara.Application.Mappings;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Catalog.Queries.GetDestinationById;

/// <summary>Handles single destination lookups.</summary>
public sealed class GetDestinationByIdQueryHandler
    : IRequestHandler<GetDestinationByIdQuery, Result<DestinationResponse>>
{
    private readonly IDestinationRepository _destinationRepository;

    /// <summary>Creates the handler.</summary>
    public GetDestinationByIdQueryHandler(IDestinationRepository destinationRepository)
    {
        _destinationRepository = destinationRepository;
    }

    /// <inheritdoc />
    public async Task<Result<DestinationResponse>> Handle(
        GetDestinationByIdQuery request,
        CancellationToken cancellationToken)
    {
        var destination = await _destinationRepository.GetByIdAsync(
            request.DestinationId,
            cancellationToken);

        // Public destination details must follow the same visibility rules
        // as destination search.
        if (destination is null ||
            destination.Status != DestinationStatus.Published ||
            !destination.City.IsActive ||
            !destination.City.Country.IsActive)
        {
            return Result.Failure<DestinationResponse>(Error.NotFound(
                "Destination.NotFound",
                $"Destination '{request.DestinationId}' was not found."));
        }

        return destination.ToResponse(request.Languages);
    }
}
