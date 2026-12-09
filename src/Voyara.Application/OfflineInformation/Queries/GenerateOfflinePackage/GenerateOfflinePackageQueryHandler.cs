using MediatR;
using Voyara.Application.DTOs;
using Voyara.Application.OfflineInformation.Services;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.OfflineInformation.Queries.GenerateOfflinePackage;

/// <summary>Handles generation of a package for a set of destinations.</summary>
public sealed class GenerateOfflinePackageQueryHandler
    : IRequestHandler<GenerateOfflinePackageQuery, Result<OfflinePackageResponse>>
{
    private readonly IOfflineContentService _content;

    /// <summary>Creates the handler.</summary>
    public GenerateOfflinePackageQueryHandler(IOfflineContentService content) => _content = content;

    /// <inheritdoc />
    public async Task<Result<OfflinePackageResponse>> Handle(
        GenerateOfflinePackageQuery request,
        CancellationToken cancellationToken)
    {
        var filter = (request.Filter ?? new OfflineInfoFilter()).Resolve();
        if (filter.IsFailure)
            return Result.Failure<OfflinePackageResponse>(filter.Error);

        return await _content.BuildPackageAsync(
            request.DestinationIds, request.Languages, filter.Value, null, null, cancellationToken);
    }
}
