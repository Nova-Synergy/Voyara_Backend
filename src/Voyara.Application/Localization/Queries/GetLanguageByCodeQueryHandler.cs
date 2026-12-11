using MediatR;
using Voyara.Application.DTOs;
using Voyara.Domain.Repositories.Localization;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Localization.Queries.GetLanguageByCode;

/// <summary>Handles single language lookups.</summary>
public sealed class GetLanguageByCodeQueryHandler
    : IRequestHandler<GetLanguageByCodeQuery, Result<LanguageResponse>>
{
    private readonly ILanguageRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetLanguageByCodeQueryHandler(ILanguageRepository repository)
    {
        _repository = repository;
    }

    /// <inheritdoc />
    public async Task<Result<LanguageResponse>> Handle(
        GetLanguageByCodeQuery request,
        CancellationToken cancellationToken)
    {
        var language = await _repository.GetByCodeAsync(
            request.Code, cancellationToken);

        if (language is null)
        {
            return Result.Failure<LanguageResponse>(
                Error.NotFound(
                    "Language.NotFound",
                    $"Language '{request.Code}' was not found."));
        }

        return new LanguageResponse(
            language.Code,
            language.Name,
            language.IsRtl);
    }
}