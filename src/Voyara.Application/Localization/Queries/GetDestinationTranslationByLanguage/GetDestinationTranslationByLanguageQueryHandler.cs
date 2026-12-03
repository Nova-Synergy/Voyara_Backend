using MediatR;
using Voyara.Application.DTOs;
using Voyara.Domain.Repositories.Catalog;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Localization.Queries.GetDestinationTranslationByLanguage;

/// <summary>Handles single translation lookups.</summary>
public sealed class GetDestinationTranslationByLanguageQueryHandler
    : IRequestHandler<GetDestinationTranslationByLanguageQuery, Result<DestinationTranslationResponse>>
{
    private readonly IDestinationRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetDestinationTranslationByLanguageQueryHandler(IDestinationRepository repository)
    {
        _repository = repository;
    }

    /// <inheritdoc />
    public async Task<Result<DestinationTranslationResponse>> Handle(
        GetDestinationTranslationByLanguageQuery request,
        CancellationToken cancellationToken)
    {
        var destination = await _repository.GetByIdAsync(request.DestinationId, cancellationToken);
        if (destination is null)
        {
            return Result.Failure<DestinationTranslationResponse>(
                Error.NotFound("Destination.NotFound", "Destination was not found."));
        }

        var code = request.LanguageCode.Trim().ToLowerInvariant();
        var translation = destination.Translations.FirstOrDefault(t => t.LanguageCode == code);
        if (translation is null)
        {
            return Result.Failure<DestinationTranslationResponse>(
                Error.NotFound("Translation.NotFound", $"The destination has no translation in '{code}'."));
        }

        return DestinationTranslationResponse.From(translation);
    }
}
