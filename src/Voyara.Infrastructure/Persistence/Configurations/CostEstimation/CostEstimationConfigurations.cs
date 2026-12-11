using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Voyara.Domain.Entities.CostEstimation;
using Voyara.Domain.ValueObjects;

namespace Voyara.Infrastructure.Persistence.Configurations.CostEstimation;

/// <summary>EF Core configuration for <see cref="CostEstimate"/>.</summary>
public sealed class CostEstimateConfiguration : IEntityTypeConfiguration<CostEstimate>
{
    public void Configure(EntityTypeBuilder<CostEstimate> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.TripId).IsRequired();
        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.CalculatedAt).IsRequired();

        builder.OwnsOne(x => x.TotalCost, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("TotalAmount")
                .HasPrecision(18, 2)
                .IsRequired();

            money.Property(m => m.Currency)
                .HasColumnName("TotalCurrency")
                .HasMaxLength(3)
                .IsFixedLength()
                .IsRequired();
        });
        builder.Navigation(x => x.TotalCost).IsRequired();

        builder.OwnsOne(x => x.EstimatedRange, range =>
        {
            range.ToTable("CostEstimateRanges");

            range.OwnsOne(r => r.Minimum, min =>
            {
                min.Property(m => m.Amount)
                    .HasColumnName("RangeMinAmount")
                    .HasPrecision(18, 2)
                    .IsRequired();

                min.Property(m => m.Currency)
                    .HasColumnName("RangeMinCurrency")
                    .HasMaxLength(3)
                    .IsFixedLength()
                    .IsRequired();
            });
            range.Navigation(r => r.Minimum).IsRequired();

            range.OwnsOne(r => r.Maximum, max =>
            {
                max.Property(m => m.Amount)
                    .HasColumnName("RangeMaxAmount")
                    .HasPrecision(18, 2)
                    .IsRequired();

                max.Property(m => m.Currency)
                    .HasColumnName("RangeMaxCurrency")
                    .HasMaxLength(3)
                    .IsFixedLength()
                    .IsRequired();
            });
            range.Navigation(r => r.Maximum).IsRequired();
        });

        builder.HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey("CostEstimateId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Lines)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>EF Core configuration for <see cref="CostLine"/>.</summary>
public sealed class CostLineConfiguration : IEntityTypeConfiguration<CostLine>
{
    public void Configure(EntityTypeBuilder<CostLine> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Category).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Description).IsRequired().HasMaxLength(500);

        builder.OwnsOne(x => x.Amount, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("Amount")
                .HasPrecision(18, 2)
                .IsRequired();

            money.Property(m => m.Currency)
                .HasColumnName("Currency")
                .HasMaxLength(3)
                .IsFixedLength()
                .IsRequired();
        });
        builder.Navigation(x => x.Amount).IsRequired();
    }
}
