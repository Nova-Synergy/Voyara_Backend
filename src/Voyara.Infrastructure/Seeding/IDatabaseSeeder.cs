namespace Voyara.Infrastructure.Seeding;

/// <summary>Runs all development database seed modules in dependency order.</summary>
public interface IDatabaseSeeder
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}
