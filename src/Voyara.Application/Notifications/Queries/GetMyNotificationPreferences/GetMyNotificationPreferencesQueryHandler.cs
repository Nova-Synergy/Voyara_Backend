using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs;
using Voyara.Domain.Repositories.Notifications;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Notifications.Queries.GetMyNotificationPreferences;

public sealed class GetMyNotificationPreferencesQueryHandler
    : IRequestHandler<GetMyNotificationPreferencesQuery, Result<IReadOnlyList<NotificationPreferenceResponse>>>
{
    private readonly INotificationPreferenceRepository _preferenceRepository;
    private readonly ICurrentUser _currentUser;

    public GetMyNotificationPreferencesQueryHandler(
        INotificationPreferenceRepository preferenceRepository,
        ICurrentUser currentUser)
    {
        _preferenceRepository = preferenceRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<NotificationPreferenceResponse>>> Handle(
        GetMyNotificationPreferencesQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is null)
        {
            return Result.Failure<IReadOnlyList<NotificationPreferenceResponse>>(
                Error.Validation("Auth.Unauthorized", "User is not authenticated."));
        }

        var preferences = await _preferenceRepository.GetByUserAsync(
            _currentUser.UserId.Value,
            cancellationToken);

        IReadOnlyList<NotificationPreferenceResponse> responses = preferences
            .Select(p => new NotificationPreferenceResponse(
                p.Id,
                p.Type,
                p.Channel,
                p.IsEnabled))
            .ToList();

        return Result.Success(responses);
    }
}