using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs;
using Voyara.Application.OfflineInformation.Services;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.OfflineInformation.Queries.GetOfflineInformation;

/// <summary>Handles retrieval of general offline information.</summary>
public sealed class GetOfflineInformationQueryHandler
    : IRequestHandler<GetOfflineInformationQuery, Result<OfflineInformationResponse>>
{
    private const OfflineSections Applicable =
        OfflineSections.SafetyGuides | OfflineSections.EmbassyContacts | OfflineSections.AwarenessArticles;

    private readonly IOfflineContentService _content;
    private readonly IDateTime _clock;

    /// <summary>Creates the handler.</summary>
    public GetOfflineInformationQueryHandler(IOfflineContentService content, IDateTime clock)
    {
        _content = content;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<Result<OfflineInformationResponse>> Handle(
        GetOfflineInformationQuery request,
        CancellationToken cancellationToken)
    {
        var filter = (request.Filter ?? new OfflineInfoFilter()).Resolve();
        if (filter.IsFailure)
            return Result.Failure<OfflineInformationResponse>(filter.Error);

        var content = await _content.GetGeneralContentAsync(filter.Value, [], cancellationToken);

        return new OfflineInformationResponse(
            _clock.UtcNow,
            OfflineSectionNames.ToNames(filter.Value.Sections & Applicable),
            content.SafetyGuides,
            content.EmbassyContacts,
            content.AwarenessArticles);
    }
}
