using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Localization;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Localization.Commands.SetDestinationTranslation;

/// <summary>Handles adding or replacing a destination translation.</summary>
public sealed class SetDestinationTranslationCommandHandler
    : IRequestHandler<SetDestinationTranslationCommand, Result>
{
    private readonly IDestinationRepository _destinationRepository;
    private readonly ILanguageRepository _languageRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Creates the handler.</summary>
    public SetDestinationTranslationCommandHandler(
        IDestinationRepository destinationRepository,
        ILanguageRepository languageRepository,
        IUnitOfWork unitOfWork)
    {
        _destinationRepository = destinationRepository;
        _languageRepository = languageRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(
        SetDestinationTranslationCommand request,
        CancellationToken cancellationToken)
    {
        var destination = await _destinationRepository.GetByIdAsync(
            request.DestinationId, cancellationToken);

        if (destination is null)
        {
            return Result.Failure(
                Error.NotFound(
                    "Destination.NotFound",
                    "Destination was not found."));
        }

        if (destination.Status == DestinationStatus.Archived)
        {
            return Result.Failure(
                Error.Conflict(
                    "Destination.Archived",
                    "An archived destination cannot be modified."));
        }

        var language = await _languageRepository.GetByCodeAsync(
            request.LanguageCode, cancellationToken);

        if (language is null)
        {
            return Result.Failure(
                Error.NotFound(
                    "Language.NotFound",
                    "Language was not found."));
        }

        destination.SetTranslation(
            language.Code,
            request.Name,
            request.Description,
            request.CultureNotes);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}