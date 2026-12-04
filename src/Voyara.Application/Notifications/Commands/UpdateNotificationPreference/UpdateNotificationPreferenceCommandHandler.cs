using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.Notifications;
using Voyara.Domain.Repositories.Notifications;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Notifications.Commands.UpdateNotificationPreference;

public sealed class UpdateNotificationPreferenceCommandHandler
    : IRequestHandler<UpdateNotificationPreferenceCommand, Result>
{
    private readonly INotificationPreferenceRepository _preferenceRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateNotificationPreferenceCommandHandler(
        INotificationPreferenceRepository preferenceRepository,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _preferenceRepository = preferenceRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateNotificationPreferenceCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is null)
        {
            return Result.Failure(
                Error.Validation("Auth.Unauthorized", "User is not authenticated."));
        }

        var existing = await _preferenceRepository.GetAsync(
            _currentUser.UserId.Value,
            request.Type,
            request.Channel,
            cancellationToken);

        if (existing is null)
        {
            var createResult = NotificationPreference.Create(
                _currentUser.UserId.Value,
                request.Type,
                request.Channel,
                request.IsEnabled);

            if (createResult.IsFailure)
            {
                return Result.Failure(createResult.Error);
            }

            _preferenceRepository.Add(createResult.Value);
        }
        else
        {
            if (request.IsEnabled)
                existing.Enable();
            else
                existing.Disable();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}