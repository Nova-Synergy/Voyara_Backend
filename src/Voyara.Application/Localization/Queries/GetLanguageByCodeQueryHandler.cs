using MediatR;
using Voyara.Domain.Repositories.Localization;
using Voyara.SharedKernel.Results;
using Voyara.Domain.Entities.Localization;

namespace Voyara.Application.Localization.Queries.GetLanguageByCode;

/// <summary>Handles single language lookups.</summary>
public sealed class GetLanguageByCodeQueryHandler
    : IRequestHandler<GetLanguageByCodeQuery, Result<Language>>
{
    private readonly ILanguageRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetLanguageByCodeQueryHandler(ILanguageRepository repository)
    {
        _repository = repository;
    }

    /// <inheritdoc />
    public async Task<Result<Language>> Handle(
        GetLanguageByCodeQuery request,
        CancellationToken cancellationToken)
    {
        var language = await _repository.GetByCodeAsync(
            request.Code, cancellationToken);

        if (language is null)
        {
            return Result.Failure<Language>(
                Error.NotFound(
                    "Language.NotFound",
                    $"Language '{request.Code}' was not found."));
        }

        return language;
    }
}