using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Localization.Commands.RemoveDestinationTranslation;

/// <summary>Handles removing a destination translation.</summary>
public sealed class RemoveDestinationTranslationCommandHandler
    : IRequestHandler<RemoveDestinationTranslationCommand, Result>
{
    private readonly IDestinationRepository _destinationRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Creates the handler.</summary>
    public RemoveDestinationTranslationCommandHandler(
        IDestinationRepository destinationRepository,
        IUnitOfWork unitOfWork)
    {
        _destinationRepository = destinationRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(
        RemoveDestinationTranslationCommand request,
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

        // The Domain enforces these rules by throwing; checking first turns them into expected errors.
        if (destination.Status == DestinationStatus.Archived)
        {
            return Result.Failure(
                Error.Conflict(
                    "Destination.Archived",
                    "An archived destination cannot be modified."));
        }

        var code = request.LanguageCode.Trim().ToLowerInvariant();
        if (destination.Translations.All(t => t.LanguageCode != code))
        {
            return Result.Failure(
                Error.NotFound(
                    "Translation.NotFound",
                    $"The destination has no translation in '{code}'."));
        }

        if (destination.Translations.Count == 1)
        {
            return Result.Failure(
                Error.Conflict(
                    "Translation.LastCannotBeRemoved",
                    "A destination must keep at least one translation."));
        }

        destination.RemoveTranslation(code);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}