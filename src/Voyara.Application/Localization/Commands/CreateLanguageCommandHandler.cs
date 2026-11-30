using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.Localization;
using Voyara.Domain.Repositories.Localization;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Localization.Commands.CreateLanguage;

/// <summary>Handles language creation.</summary>
public sealed class CreateLanguageCommandHandler
    : IRequestHandler<CreateLanguageCommand, Result<string>>
{
    private readonly ILanguageRepository _languageRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Creates the handler.</summary>
    public CreateLanguageCommandHandler(
        ILanguageRepository languageRepository,
        IUnitOfWork unitOfWork)
    {
        _languageRepository = languageRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result<string>> Handle(
        CreateLanguageCommand request,
        CancellationToken cancellationToken)
    {
        if (await _languageRepository.ExistsByCodeAsync(
            request.Code, cancellationToken))
        {
            return Result.Failure<string>(
                Error.Conflict(
                    "Language.DuplicateCode",
                    "A language with this code already exists."));
        }

        var language = Language.Create(
            request.Code,
            request.Name,
            request.IsRtl);

        _languageRepository.Add(language);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return language.Code;
    }
}