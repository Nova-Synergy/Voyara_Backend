using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Infrastructure.Persistence.Configurations.Culture_Rules;

namespace Voyara.Infrastructure.Persistence;

/// <summary>Same name and namespace as the real context, with only the LocalRule mapping.</summary>
public sealed class VoyaraDbContext : DbContext
{
    public VoyaraDbContext(DbContextOptions<VoyaraDbContext> options) : base(options) { }

    public DbSet<LocalRule> LocalRules => Set<LocalRule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfiguration(new LocalRuleConfiguration());
}
