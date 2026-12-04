using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Voyara.SharedKernel.Entities;

namespace Voyara.Infrastructure.Persistence.Configurations.LocalInfo;

/// <summary>Maps the audit columns shared by the local information entities.</summary>
internal static class ConfigureAudit
{
    /// <summary>Configures <see cref="AuditableEntity"/> columns.</summary>
    /// <param name="builder">The entity builder.</param>
    public static void Apply<TEntity>(EntityTypeBuilder<TEntity> builder)
        where TEntity : AuditableEntity
    {
        builder.Property(e => e.IsDeleted).IsRequired();
        builder.Property(e => e.CreatedBy).IsRequired(false).HasMaxLength(100);
        builder.Property(e => e.UpdatedBy).IsRequired(false).HasMaxLength(100);
    }
}
