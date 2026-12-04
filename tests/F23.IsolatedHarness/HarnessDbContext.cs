using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Infrastructure.Persistence.Configurations.LocalInfo;

namespace Voyara.Infrastructure.Persistence;

/// <summary>Same name and namespace as the real context, with only the F23 mappings.</summary>
public sealed class VoyaraDbContext : DbContext
{
    public VoyaraDbContext(DbContextOptions<VoyaraDbContext> options) : base(options) { }

    public DbSet<SafetyGuide> SafetyGuides => Set<SafetyGuide>();
    public DbSet<EmbassyContact> EmbassyContacts => Set<EmbassyContact>();
    public DbSet<EmergencyContact> EmergencyContacts => Set<EmergencyContact>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new SafetyGuideConfiguration());
        modelBuilder.ApplyConfiguration(new EmbassyContactConfiguration());
        modelBuilder.ApplyConfiguration(new EmergencyContactConfiguration());
    }
}
