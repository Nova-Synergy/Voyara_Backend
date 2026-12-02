using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Voyara.Domain.Entities.LocalInfo;

namespace Voyara.Infrastructure.Persistence.Configurations.LocalInfo;

/// <summary>Mapping for <see cref="EmbassyContact"/>.</summary>
public sealed class EmbassyContactConfiguration : IEntityTypeConfiguration<EmbassyContact>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EmbassyContact> builder)
    {
        builder.ToTable("embassy_contacts");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.HostCountryCode).HasMaxLength(2).IsFixedLength().IsRequired();
        builder.Property(e => e.RepresentedNationalityCode).HasMaxLength(2).IsFixedLength().IsRequired();
        builder.Property(e => e.PhoneNumber).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Address).HasMaxLength(500).IsRequired(false);

        ConfigureAudit.Apply(builder);
        builder.HasQueryFilter(e => !e.IsDeleted);

        // Supports "embassies of this nationality in this country" lookups.
        builder.HasIndex(e => new { e.HostCountryCode, e.RepresentedNationalityCode });
    }
}
