using Microsoft.EntityFrameworkCore;

using Voyara.Domain.Entities.AiAssistant;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.Community;
using Voyara.Domain.Entities.CostEstimation;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Entities.Identity;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Entities.Transportation;
using Voyara.Domain.Entities.Geography;
using Voyara.Domain.Entities.Localization;
using Voyara.Domain.Entities.Moderation;
using Voyara.Domain.Entities.TripAndJourney;
using Voyara.Infrastructure.Persistence.Outbox;
using Voyara.Domain.Entities.Notifications;

namespace Voyara.Infrastructure.Persistence;

/// <summary>EF Core context for the platform; module configurations are applied from this assembly.</summary>
public sealed class VoyaraDbContext : DbContext
{
    /// <summary>Creates the context.</summary>
    public VoyaraDbContext(DbContextOptions<VoyaraDbContext> options)
        : base(options)
    {
    }

    /// <summary>User accounts (aggregate root: roles, refresh tokens).</summary>
    public DbSet<User> Users => Set<User>();

    public DbSet<Language> Languages => Set<Language>();
    /// <summary>Authorization roles.</summary>
    public DbSet<Role> Roles => Set<Role>();

    /// <summary>Tourist interests.</summary>
    public DbSet<Interest> Interests => Set<Interest>();

    /// <summary>Tourist profiles (aggregate root: interests, visit history).</summary>
    public DbSet<TouristProfile> TouristProfiles => Set<TouristProfile>();

    /// <summary>Catalog destinations (reference aggregate).</summary>
    public DbSet<Country> Countries => Set<Country>();


    /// <summary>Cities (children of the country aggregate).</summary>
    public DbSet<City> Cities => Set<City>();

    /// <summary>Catalog destinations (reference aggregate).</summary>
    public DbSet<Destination> Destinations => Set<Destination>();

    /// <summary>Tourist reviews.</summary>
    public DbSet<Review> Reviews => Set<Review>();


    /// <summary>Photos attached to reviews.</summary>
    public DbSet<ReviewPhoto> ReviewPhotos => Set<ReviewPhoto>();

    /// <summary>Saved user destinations.</summary>
    public DbSet<Favorite> Favorites => Set<Favorite>();

    /// <summary>Proposals for new tourism places.</summary>
    public DbSet<PlaceSuggestion> PlaceSuggestions
        => Set<PlaceSuggestion>();


    /// <summary>Photos attached to place suggestions.</summary>
    public DbSet<SuggestionPhoto> SuggestionPhotos
        => Set<SuggestionPhoto>();

    /// <summary>Trips planned by tourists (aggregate root).</summary>
    public DbSet<Trip> Trips => Set<Trip>();

    /// <summary>Destination categories.</summary>
    public DbSet<Category> Categories => Set<Category>();
    /// <summary>Transactional outbox messages.</summary>
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    /// <summary>Reference data for transport types.</summary>
    public DbSet<TransportType> TransportTypes => Set<TransportType>();

    /// <summary>City transport aggregates.</summary>
    public DbSet<CityTransport> CityTransports => Set<CityTransport>();

    /// <summary>Cultural, legal and behavioral rule aggregates.</summary>
    public DbSet<LocalRule> LocalRules => Set<LocalRule>();

    /// <summary>Safety guides (ordered steps).</summary>
    public DbSet<SafetyGuide> SafetyGuides => Set<SafetyGuide>();

    /// <summary>Embassy and consulate contacts.</summary>
    public DbSet<EmbassyContact> EmbassyContacts => Set<EmbassyContact>();

    /// <summary>Tourist awareness articles.</summary>
    public DbSet<AwarenessArticle> AwarenessArticles => Set<AwarenessArticle>();

    /// <summary>Emergency numbers of a country, a city or a destination.</summary>
    public DbSet<EmergencyContact> EmergencyContacts => Set<EmergencyContact>();

    /// <summary>Moderation reports filed by users.</summary>
    public DbSet<Report> Reports => Set<Report>();

    /// <summary>Append-only moderation audit records.</summary>
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    /// <summary>Trip journeys.</summary>
    public DbSet<Journey> Journeys => Set<Journey>();

    /// <summary>Journey cost estimates.</summary>
    public DbSet<CostEstimate> CostEstimates => Set<CostEstimate>();

    /// <summary>AI assistant conversations.</summary>
    public DbSet<Conversation> Conversations => Set<Conversation>();

    /// <summary>Recommendation audit logs.</summary>
    public DbSet<RecommendationLog> RecommendationLogs => Set<RecommendationLog>();

    /// <summary>In-app notifications delivered to users.</summary>
    public DbSet<Notification> Notifications => Set<Notification>();

    /// <summary>User notification delivery preferences.</summary>
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VoyaraDbContext).Assembly);
    }
}
