using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Voyara.Domain.Entities.Notifications;

namespace Voyara.Infrastructure.Persistence.Configurations.Notifications;

public sealed class NotificationPreferenceConfiguration : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.ToTable("notification_preferences");
        builder.HasKey(preference => preference.Id);

        builder.Property(preference => preference.UserId)
            .IsRequired();

        builder.Property(preference => preference.Type)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(preference => preference.Channel)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(preference => preference.IsEnabled)
            .IsRequired();

        builder.HasIndex(preference => new { preference.UserId, preference.Type, preference.Channel })
            .IsUnique();

        builder.HasQueryFilter(preference => !preference.IsDeleted);
    }
}