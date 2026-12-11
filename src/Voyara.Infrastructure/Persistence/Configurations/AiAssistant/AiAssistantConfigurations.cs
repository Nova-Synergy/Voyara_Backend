using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Voyara.Domain.Entities.AiAssistant;

namespace Voyara.Infrastructure.Persistence.Configurations.AiAssistant;

/// <summary>EF Core configuration for <see cref="Conversation"/>.</summary>
public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.Language).IsRequired().HasMaxLength(16);
        builder.Property(x => x.State).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.StartedAt).IsRequired();
        builder.Property(x => x.JourneyId).IsRequired(false);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        var interestsComparer = new ValueComparer<IReadOnlyList<string>>(
            (c1, c2) => (c1 == null && c2 == null) || (c1 != null && c2 != null && c1.SequenceEqual(c2)),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToList().AsReadOnly());

        builder.OwnsOne(x => x.Requirements, req =>
        {
            req.Property(r => r.Country).HasMaxLength(100);
            req.Property(r => r.DurationDays);
            req.Property(r => r.BudgetAmount).HasPrecision(18, 2);
            req.Property(r => r.BudgetCurrency).HasMaxLength(3);
            req.Property(r => r.TravelStyle).HasMaxLength(50);
            req.Property(r => r.TransportPreference).HasMaxLength(50);
            req.Property(r => r.Interests)
                .HasConversion(
                    v => string.Join('|', v),
                    v => string.IsNullOrEmpty(v)
                        ? Array.Empty<string>()
                        : v.Split('|', StringSplitOptions.RemoveEmptyEntries).ToList().AsReadOnly())
                .HasMaxLength(1000)
                .Metadata.SetValueComparer(interestsComparer);
        });

        builder.HasMany(x => x.Messages)
            .WithOne()
            .HasForeignKey(x => x.ConversationId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Messages)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => x.UserId);
    }
}

/// <summary>EF Core configuration for <see cref="Message"/>.</summary>
public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ConversationId).IsRequired();
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Content).IsRequired();
        builder.Property(x => x.TokensUsed).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
    }
}

/// <summary>EF Core configuration for <see cref="RecommendationLog"/>.</summary>
public sealed class RecommendationLogConfiguration : IEntityTypeConfiguration<RecommendationLog>
{
    public void Configure(EntityTypeBuilder<RecommendationLog> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Score).IsRequired();
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.DestinationId).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Destination)
            .WithMany()
            .HasForeignKey(x => x.DestinationId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.DestinationId);
    }
}
