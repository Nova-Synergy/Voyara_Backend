using MediatR;
using Voyara.Domain.Entities.Localization;
using Voyara.Domain.Repositories.Catalog;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Localization.Queries.GetDestinationTranslations;

/// <summary>Handles listing the translations of a destination.</summary>
public sealed class GetDestinationTranslationsQueryHandler
    : IRequestHandler<GetDestinationTranslationsQuery,
        Result<IReadOnlyList<DestinationTranslationResponse>>>
{
    private readonly IDestinationRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetDestinationTranslationsQueryHandler(
        IDestinationRepository repository)
    {
        _repository = repository;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<DestinationTranslationResponse>>> Handle(
        GetDestinationTranslationsQuery request,
        CancellationToken cancellationToken)
    {
        var destination = await _repository.GetByIdAsync(
            request.DestinationId, cancellationToken);

        if (destination is null)
        {
            return Result.Failure<IReadOnlyList<DestinationTranslationResponse>>(
                Error.NotFound(
                    "Destination.NotFound",
                    "Destination was not found."));
        }

        return Result.Success<IReadOnlyList<DestinationTranslationResponse>>(
            destination.Translations.Select(DestinationTranslationResponse.From).ToList());
    }
}
