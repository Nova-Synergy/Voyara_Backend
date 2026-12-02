using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Voyara.Domain.Entities.LocalInfo;

namespace Voyara.Infrastructure.Persistence.Configurations.LocalInfo;

/// <summary>Mapping for <see cref="AwarenessArticle"/>.</summary>
public sealed class AwarenessArticleConfiguration : IEntityTypeConfiguration<AwarenessArticle>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AwarenessArticle> builder)
    {
        builder.ToTable("awareness_articles");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.Title).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Body).IsRequired();
        builder.Property(a => a.Topic).HasMaxLength(100).IsRequired();
        builder.Property(a => a.Source).HasMaxLength(500).IsRequired();

        // Stored as text so the table stays readable and survives reordering of enum members.
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(a => a.LastReviewedAt).IsRequired(false);

        ConfigureAudit.Apply(builder);
        builder.HasQueryFilter(a => !a.IsDeleted);

        // Supports "published articles of this topic" lookups.
        builder.HasIndex(a => new { a.Status, a.Topic });
    }
}
