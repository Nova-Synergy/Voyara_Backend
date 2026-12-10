using MediatR;
using Voyara.Application.Abstractions.Events;
using Voyara.Domain.Events.Community;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Community;

namespace Voyara.Application.Community.EventHandlers;

/// <summary>
/// Recalculates destination rating statistics when a review event changes
/// whether a review contributes to the public destination rating.
/// </summary>
public sealed class ReviewRatingUpdatedEventHandler :
    INotificationHandler<DomainEventNotification<ReviewApprovedDomainEvent>>,
    INotificationHandler<DomainEventNotification<ReviewReportedDomainEvent>>,
    INotificationHandler<DomainEventNotification<ReviewHiddenDomainEvent>>,
    INotificationHandler<DomainEventNotification<ReviewUpdatedDomainEvent>>,
    INotificationHandler<DomainEventNotification<ReviewDeletedDomainEvent>>
{
    private readonly IDestinationRepository _destinationRepository;
    private readonly IReviewRepository _reviewRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReviewRatingUpdatedEventHandler"/> class.
    /// </summary>
    /// <param name="destinationRepository">The repository used to retrieve destination aggregates.</param>
    /// <param name="reviewRepository">The repository used to calculate approved review statistics.</param>
    public ReviewRatingUpdatedEventHandler(
        IDestinationRepository destinationRepository,
        IReviewRepository reviewRepository)
    {
        _destinationRepository = destinationRepository;
        _reviewRepository = reviewRepository;
    }

    /// <summary>
    /// Handles <see cref="ReviewApprovedDomainEvent"/> notifications by recalculating
    /// rating statistics for the affected destination.
    /// </summary>
    /// <param name="notification">The domain event notification containing the <see cref="ReviewApprovedDomainEvent"/>.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous rating update operation.</returns>
    public Task Handle(
        DomainEventNotification<ReviewApprovedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        return UpdateDestinationRatingAsync(
            notification.DomainEvent.DestinationId,
            cancellationToken);
    }

    /// <summary>
    /// Handles <see cref="ReviewReportedDomainEvent"/> notifications by recalculating
    /// rating statistics for the affected destination.
    /// </summary>
    /// <param name="notification">The domain event notification containing the <see cref="ReviewReportedDomainEvent"/>.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous rating update operation.</returns>
    public Task Handle(
        DomainEventNotification<ReviewReportedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        return UpdateDestinationRatingAsync(
            notification.DomainEvent.DestinationId,
            cancellationToken);
    }

    /// <summary>
    /// Handles <see cref="ReviewHiddenDomainEvent"/> notifications by recalculating
    /// rating statistics for the affected destination.
    /// </summary>
    /// <param name="notification">The domain event notification containing the <see cref="ReviewHiddenDomainEvent"/>.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous rating update operation.</returns>
    public Task Handle(
        DomainEventNotification<ReviewHiddenDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        return UpdateDestinationRatingAsync(
            notification.DomainEvent.DestinationId,
            cancellationToken);
    }

    /// <summary>
    /// Handles <see cref="ReviewUpdatedDomainEvent"/> notifications by recalculating
    /// rating statistics for the affected destination.
    /// </summary>
    /// <param name="notification">The domain event notification containing the <see cref="ReviewUpdatedDomainEvent"/>.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous rating update operation.</returns>
    public Task Handle(
        DomainEventNotification<ReviewUpdatedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        return UpdateDestinationRatingAsync(
            notification.DomainEvent.DestinationId,
            cancellationToken);
    }

    /// <summary>
    /// Handles <see cref="ReviewDeletedDomainEvent"/> notifications by recalculating
    /// rating statistics for the affected destination.
    /// </summary>
    /// <param name="notification">The domain event notification containing the <see cref="ReviewDeletedDomainEvent"/>.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous rating update operation.</returns>
    public Task Handle(
        DomainEventNotification<ReviewDeletedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        return UpdateDestinationRatingAsync(
            notification.DomainEvent.DestinationId,
            cancellationToken);
    }

    /// <summary>
    /// Loads the target destination and applies updated approved review statistics if the destination still exists.
    /// </summary>
    /// <param name="destinationId">The identifier of the destination whose rating statistics are recalculated.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    private async Task UpdateDestinationRatingAsync(
        Guid destinationId,
        CancellationToken cancellationToken)
    {
        var destination = await _destinationRepository.GetByIdAsync(
            destinationId,
            cancellationToken);

        // The destination may no longer exist.
        if (destination is null)
        {
            return;
        }

        var statistics = await _reviewRepository
            .GetApprovedStatisticsByDestinationAsync(
                destinationId,
                cancellationToken);

        destination.ApplyReviewStatistics(
            statistics.AverageRating,
            statistics.ReviewCount);
    }
}