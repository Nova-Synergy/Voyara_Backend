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
        builder.Property(e => e.HostCountryCode).HasMaxLength(2).IsRequired();
        builder.Property(e => e.RepresentedNationalityCode).HasMaxLength(2).IsRequired();
        builder.Property(e => e.PhoneNumber).HasMaxLength(30).IsRequired();
        builder.Property(e => e.Address).HasMaxLength(500);

        // The main query: the embassies located in a country, optionally of one nationality.
        builder.HasIndex(e => new { e.HostCountryCode, e.RepresentedNationalityCode });
        builder.HasQueryFilter(e => !e.IsDeleted);
    }
}
