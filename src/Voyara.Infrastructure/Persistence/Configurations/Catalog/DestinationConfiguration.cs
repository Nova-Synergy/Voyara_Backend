using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetTopologySuite.Geometries;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Enums;
using Voyara.Domain.ValueObjects;

namespace Voyara.Infrastructure.Persistence.Configurations.Catalog;

/// <summary>
/// Mapping for the Destination aggregate: status conversion, soft-delete filter,
/// SQL Server row-version concurrency and GeoPoint-to-Point conversion.
/// </summary>
public sealed class DestinationConfiguration : IEntityTypeConfiguration<Destination>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Destination> builder)
    {
        builder.ToTable("destinations");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(d => d.Status);

        builder.HasQueryFilter(d => !d.IsDeleted);

        // Optimistic concurrency via SQL Server rowversion shadow column.
        builder.Property<byte[]>("RowVersion").IsRowVersion();

        builder.Property(d => d.Location)
            .HasConversion(
                geoPoint => new Point(geoPoint.Longitude, geoPoint.Latitude) { SRID = 4326 },
                point => GeoPoint.Create(point.Y, point.X).Value)
            .HasColumnType("geometry");
    }
}
