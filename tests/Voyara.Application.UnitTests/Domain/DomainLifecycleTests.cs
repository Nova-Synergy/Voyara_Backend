using Voyara.Domain.Entities.AiAssistant;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.TripAndJourney;
using Voyara.Domain.Enums;
using Voyara.Domain.ValueObjects;
using Xunit;

namespace Voyara.Application.UnitTests.Domain;

public sealed class DomainLifecycleTests
{
    [Fact]
    public void Destination_ShouldEnforcePublishAndArchiveLifecycle()
    {
        var location = GeoPoint.Create(30.0444, 31.2357).Value;
        var destination = Destination.Create(
            location,
            Guid.NewGuid(),
            Guid.NewGuid(),
            60,
            "en",
            "Egyptian Museum",
            "Historic museum",
            null);

        Assert.Equal(DestinationStatus.Draft, destination.Status);
        destination.Publish();
        Assert.Equal(DestinationStatus.Published, destination.Status);
        Assert.Throws<InvalidOperationException>(() => destination.Publish());

        destination.Archive();
        Assert.Equal(DestinationStatus.Archived, destination.Status);
        Assert.Throws<InvalidOperationException>(() => destination.Archive());
    }

    [Fact]
    public void GeoPoint_ShouldRejectOutOfRangeCoordinates()
    {
        Assert.True(GeoPoint.Create(91, 0).IsFailure);
        Assert.True(GeoPoint.Create(-91, 0).IsFailure);
        Assert.True(GeoPoint.Create(0, 181).IsFailure);
        Assert.True(GeoPoint.Create(0, -181).IsFailure);
        Assert.True(GeoPoint.Create(29.9792, 31.1342).IsSuccess);
    }

    [Fact]
    public void Trip_ShouldEnforceDatesAndShareRevocation()
    {
        var userId = Guid.NewGuid();
        var start = new DateOnly(2026, 12, 10);
        var end = new DateOnly(2026, 12, 15);

        Assert.Throws<ArgumentException>(() => Trip.Create(Guid.Empty, "Trip", start, end));
        Assert.Throws<ArgumentException>(() => Trip.Create(userId, " ", start, end));
        Assert.Throws<ArgumentException>(() => Trip.Create(userId, "Trip", end, start));

        var trip = Trip.Create(userId, "Red Sea", start, end, Visibility.Private);
        var share = trip.Share(DateTime.UtcNow.AddDays(3));
        Assert.True(share.IsActive);

        trip.RevokeShare(share.Token);
        Assert.False(share.IsActive);
        Assert.NotNull(share.RevokedAt);
    }

    [Fact]
    public void Conversation_ShouldRejectMessagesAfterArchiveOrComplete()
    {
        var conv = Conversation.Create(Guid.NewGuid(), "en");
        conv.AddMessage(MessageRole.User, "Plan my trip", 10);
        Assert.Single(conv.Messages);

        conv.Archive();
        Assert.Equal(ConversationState.Archived, conv.State);
        Assert.Throws<InvalidOperationException>(() => conv.AddMessage(MessageRole.User, "More", 5));
    }
}
