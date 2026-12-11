using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Voyara.Domain.Entities.TripAndJourney;

namespace Voyara.Infrastructure.Persistence.Configurations.TripAndJourney;

/// <summary>EF Core configuration for <see cref="Trip"/>.</summary>
public sealed class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.StartDate).IsRequired();
        builder.Property(x => x.EndDate).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Visibility).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.JourneyId).IsRequired(false);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Journey)
            .WithOne()
            .HasForeignKey<Trip>(x => x.JourneyId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(x => x.Shares)
            .WithOne()
            .HasForeignKey(x => x.TripId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Shares)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => x.UserId);
    }
}

/// <summary>EF Core configuration for <see cref="TripShare"/>.</summary>
public sealed class TripShareConfiguration : IEntityTypeConfiguration<TripShare>
{
    public void Configure(EntityTypeBuilder<TripShare> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.TripId).IsRequired();
        builder.Property(x => x.Token).IsRequired().HasMaxLength(64);
        builder.Property(x => x.ExpiresAt).IsRequired(false);
        builder.Property(x => x.RevokedAt).IsRequired(false);
        builder.Ignore(x => x.IsActive);

        builder.HasIndex(x => x.Token).IsUnique();
    }
}

/// <summary>EF Core configuration for <see cref="Journey"/>.</summary>
public sealed class JourneyConfiguration : IEntityTypeConfiguration<Journey>
{
    public void Configure(EntityTypeBuilder<Journey> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.TripId).IsRequired(false);
        builder.Property(x => x.UserId).IsRequired(false);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.TotalDays).IsRequired();
        builder.Property(x => x.GeneratedByAI).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();

        builder.HasMany(x => x.Days)
            .WithOne()
            .HasForeignKey(x => x.JourneyId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Days)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.CostSnapshots)
            .WithOne()
            .HasForeignKey("JourneyId")
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.CostSnapshots)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => x.TripId);
    }
}

/// <summary>EF Core configuration for <see cref="JourneyDay"/>.</summary>
public sealed class JourneyDayConfiguration : IEntityTypeConfiguration<JourneyDay>
{
    public void Configure(EntityTypeBuilder<JourneyDay> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.JourneyId).IsRequired();
        builder.Property(x => x.DayNumber).IsRequired();
        builder.Property(x => x.Date).IsRequired(false);

        builder.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.JourneyDayId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>EF Core configuration for <see cref="JourneyItem"/>.</summary>
public sealed class JourneyItemConfiguration : IEntityTypeConfiguration<JourneyItem>
{
    public void Configure(EntityTypeBuilder<JourneyItem> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.JourneyDayId).IsRequired();
        builder.Property(x => x.DestinationId).IsRequired();
        builder.Property(x => x.CityId).IsRequired(false);
        builder.Property(x => x.SortOrder).IsRequired();
        builder.Property(x => x.StartTime).IsRequired(false);
        builder.Property(x => x.EndTime).IsRequired(false);
        builder.Property(x => x.Transport).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Visited).IsRequired();

        builder.HasOne(x => x.Destination)
            .WithMany()
            .HasForeignKey(x => x.DestinationId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.City)
            .WithMany()
            .HasForeignKey(x => x.CityId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
