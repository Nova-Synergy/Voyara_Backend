using MediatR;
using Voyara.Application.DTOs;
using Voyara.Application.OfflineInformation.Services;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.OfflineInformation.Queries.GetDestinationOfflineData;

/// <summary>Handles retrieval of one destination's offline data.</summary>
public sealed class GetDestinationOfflineDataQueryHandler
    : IRequestHandler<GetDestinationOfflineDataQuery, Result<DestinationOfflineDataResponse>>
{
    private readonly IOfflineContentService _content;

    /// <summary>Creates the handler.</summary>
    public GetDestinationOfflineDataQueryHandler(IOfflineContentService content) => _content = content;

    /// <inheritdoc />
    public async Task<Result<DestinationOfflineDataResponse>> Handle(
        GetDestinationOfflineDataQuery request,
        CancellationToken cancellationToken)
    {
        var filter = (request.Filter ?? new OfflineInfoFilter()).Resolve();
        if (filter.IsFailure)
            return Result.Failure<DestinationOfflineDataResponse>(filter.Error);

        var destinations = await _content.GetDestinationsAsync(
            [request.DestinationId], request.Languages, filter.Value, cancellationToken);

        return destinations.Count == 0
            ? Result.Failure<DestinationOfflineDataResponse>(OfflineErrors.DestinationNotFound(request.DestinationId))
            : Result.Success(destinations[0]);
    }
}
