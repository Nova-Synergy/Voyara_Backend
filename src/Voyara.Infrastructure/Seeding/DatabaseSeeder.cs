using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Seeding;

/// <summary>Coordinates module seeders atomically and in their declared dependency order.</summary>
public sealed class DatabaseSeeder : IDatabaseSeeder
{
    private readonly VoyaraDbContext _dbContext;
    private readonly IReadOnlyList<IDatabaseSeedModule> _modules;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        VoyaraDbContext dbContext,
        IEnumerable<IDatabaseSeedModule> modules,
        ILogger<DatabaseSeeder> logger)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        ArgumentNullException.ThrowIfNull(modules);
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _modules = modules.OrderBy(module => module.Order).ToArray();
        if (_modules.Select(module => module.Order).Distinct().Count() != _modules.Count)
        {
            throw new ArgumentException("Each database seed module must have a unique execution order.",
                nameof(modules));
        }
    }

    /// <inheritdoc />
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting development database seeding for {ModuleCount} modules.",
            _modules.Count);

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var inserted = 0;
        var skipped = 0;
        try
        {
            foreach (var module in _modules)
            {
                _logger.LogInformation("Running development seed module {SeedModule}.", module.Name);
                SeedModuleResult result;
                try
                {
                    result = await module.SeedAsync(_dbContext, cancellationToken);
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Development seed module {SeedModule} failed.", module.Name);
                    throw;
                }

                inserted += result.Inserted;
                skipped += result.Skipped;
                _logger.LogInformation(
                    "Completed development seed module {SeedModule}: inserted {InsertedCount}, skipped {SkippedCount}.",
                    module.Name, result.Inserted, result.Skipped);
            }

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            _logger.LogInformation(
                "Development database seeding completed: inserted {InsertedCount}, skipped {SkippedCount}.",
                inserted, skipped);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception,
                "Development database seeding failed; the seed transaction will be rolled back.");
            throw;
        }
    }
}
