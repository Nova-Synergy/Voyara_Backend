using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Seeding;

/// <summary>A bounded module seeder that runs after its lower-order dependencies.</summary>
public interface IDatabaseSeedModule
{
    string Name { get; }
    int Order { get; }

    Task<SeedModuleResult> SeedAsync(
        VoyaraDbContext dbContext,
        CancellationToken cancellationToken = default);
}

/// <summary>Counts produced by one module seeder.</summary>
public sealed record SeedModuleResult(int Inserted, int Skipped);
