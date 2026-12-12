using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Voyara.Domain.Entities.Notifications;

namespace Voyara.Infrastructure.Persistence.Configurations.Notifications;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");
        builder.HasKey(notification => notification.Id);

        builder.Property(notification => notification.UserId)
            .IsRequired();

        builder.Property(notification => notification.Type)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(notification => notification.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(notification => notification.Body)
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(notification => notification.Channel)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(notification => notification.IsRead)
            .IsRequired();

        builder.OwnsOne(notification => notification.Payload, payloadBuilder =>
        {
            payloadBuilder.Property(payload => payload.Json)
                .HasColumnName("payload")
                .HasMaxLength(4000)
                .IsRequired(false);
        });

        builder.HasIndex(notification => new { notification.UserId, notification.IsRead });
        builder.HasIndex(notification => new { notification.UserId, notification.CreatedAt });
        builder.HasQueryFilter(notification => !notification.IsDeleted);
    }
}