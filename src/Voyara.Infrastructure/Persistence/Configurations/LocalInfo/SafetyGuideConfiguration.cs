using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Voyara.Domain.Entities.LocalInfo;

namespace Voyara.Infrastructure.Persistence.Configurations.LocalInfo;

/// <summary>Mapping for <see cref="SafetyGuide"/>; its steps are stored as one JSON text column.</summary>
public sealed class SafetyGuideConfiguration : IEntityTypeConfiguration<SafetyGuide>
{
    /// <summary>Maximum stored length of a title.</summary>
    public const int MaxTitleLength = 200;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SafetyGuide> builder)
    {
        builder.ToTable("safety_guides");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();

        builder.Property(g => g.Title).HasMaxLength(MaxTitleLength).IsRequired();

        var comparer = new ValueComparer<List<string>>(
            (left, right) => left!.SequenceEqual(right!),
            list => list.Aggregate(0, (hash, step) => HashCode.Combine(hash, step.GetHashCode())),
            list => list.ToList());

        builder.Property(g => g.Steps)
            .HasConversion(
                steps => JsonSerializer.Serialize(steps, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>(),
                comparer)
            .IsRequired();

        ConfigureAudit.Apply(builder);
        builder.HasQueryFilter(g => !g.IsDeleted);
    }
}
