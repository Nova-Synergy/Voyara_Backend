using MediatR;
using Voyara.Domain.Entities.Localization;
using Voyara.Domain.Repositories.Localization;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Localization.Queries.GetAllLanguages;

/// <summary>Handles language listing.</summary>
public sealed class GetAllLanguagesQueryHandler
    : IRequestHandler<GetAllLanguagesQuery, Result<IReadOnlyList<Language>>>
{
    private readonly ILanguageRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetAllLanguagesQueryHandler(ILanguageRepository repository)
    {
        _repository = repository;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<Language>>> Handle(
        GetAllLanguagesQuery request,
        CancellationToken cancellationToken)
    {
        var languages = await _repository.GetAllAsync(cancellationToken);

        // C# has no implicit conversion from an interface type, so the result is built explicitly.
        return Result.Success(languages);
    }
}