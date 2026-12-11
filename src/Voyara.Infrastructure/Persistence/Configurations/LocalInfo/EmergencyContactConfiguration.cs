using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Entities.LocalInfo;

namespace Voyara.Infrastructure.Persistence.Configurations.LocalInfo;

/// <summary>
/// Mapping for <see cref="EmergencyContact"/>. The place it applies to is the owned <see cref="RuleScope"/> value
/// object, stored in the same (Scope, ScopeId) columns that <c>local_rules</c> uses.
/// </summary>
public sealed class EmergencyContactConfiguration : IEntityTypeConfiguration<EmergencyContact>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EmergencyContact> builder)
    {
        builder.ToTable("emergency_contacts");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(c => c.Name).HasMaxLength(EmergencyContact.MaxNameLength).IsRequired();
        builder.Property(c => c.PhoneNumber).HasMaxLength(EmergencyContact.MaxPhoneNumberLength).IsRequired();
        builder.Property(c => c.Notes).HasMaxLength(EmergencyContact.MaxNotesLength);

        builder.OwnsOne(c => c.Scope, scope =>
        {
            scope.Property(s => s.Type).HasColumnName("Scope").HasConversion<string>().HasMaxLength(20).IsRequired();
            scope.Property(s => s.TargetId).HasColumnName("ScopeId").HasMaxLength(50).IsRequired();

            // The most common query: all contacts of a given scope. The target is referenced by Id only (no foreign key).
            scope.HasIndex(s => new { s.Type, s.TargetId });
        });
        builder.Navigation(c => c.Scope).IsRequired();

        builder.HasQueryFilter(c => !c.IsDeleted);
    }
}
