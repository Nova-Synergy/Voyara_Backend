using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Localization.Services;
using Voyara.Domain.Repositories.Localization;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Localization.Commands.DeleteLanguage;

/// <summary>Handles language removal.</summary>
public sealed class DeleteLanguageCommandHandler
    : IRequestHandler<DeleteLanguageCommand, Result>
{
    private readonly ILanguageRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Creates the handler.</summary>
    public DeleteLanguageCommandHandler(
        ILanguageRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(
        DeleteLanguageCommand request,
        CancellationToken cancellationToken)
    {
        var language = await _repository.GetByCodeAsync(
            request.Code, cancellationToken);

        if (language is null)
        {
            return Result.Failure(
                Error.NotFound(
                    "Language.NotFound",
                    $"Language '{request.Code}' was not found."));
        }

        if (language.Code == LanguagePreferences.DefaultCode)
        {
            return Result.Failure(
                Error.Conflict(
                    "Language.DefaultCannotBeDeleted",
                    "The default language cannot be deleted."));
        }

        if (await _repository.HasTranslationsAsync(language.Code, cancellationToken))
        {
            return Result.Failure(
                Error.Conflict(
                    "Language.InUse",
                    $"Language '{language.Code}' has translations and cannot be deleted."));
        }

        _repository.Remove(language);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}