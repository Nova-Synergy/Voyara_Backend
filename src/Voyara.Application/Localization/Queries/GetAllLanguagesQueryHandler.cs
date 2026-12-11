using MediatR;
using Voyara.Application.DTOs;
using Voyara.Domain.Repositories.Localization;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Localization.Queries.GetAllLanguages;

/// <summary>Handles language listing.</summary>
public sealed class GetAllLanguagesQueryHandler
    : IRequestHandler<GetAllLanguagesQuery, Result<IReadOnlyList<LanguageResponse>>>
{
    private readonly ILanguageRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetAllLanguagesQueryHandler(ILanguageRepository repository)
    {
        _repository = repository;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<LanguageResponse>>> Handle(
        GetAllLanguagesQuery request,
        CancellationToken cancellationToken)
    {
        var languages = await _repository.GetAllAsync(cancellationToken);

        return Result.Success<IReadOnlyList<LanguageResponse>>(languages
            .Select(language => new LanguageResponse(
                language.Code,
                language.Name,
                language.IsRtl))
            .ToList());
    }
}