using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Voyara.Domain.Entities.Localization;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Seeding;

/// <summary>Seeds supported languages used by translations.</summary>
public sealed class LocalizationSeedModule(
    IJsonSeedDataLoader jsonLoader,
    ILogger<LocalizationSeedModule> logger) : IDatabaseSeedModule
{
    public string Name => "Localization";
    public int Order => 10;

    public async Task<SeedModuleResult> SeedAsync(
        VoyaraDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var records = await jsonLoader.LoadAsync<LanguageSeedRecord>(
            Path.Combine("Localization", "languages.json"), cancellationToken: cancellationToken);
        SeedDataEntityKey.EnsureUnique(
            records, record => record.Code.Trim().ToLowerInvariant(), "Localization/languages.json");

        var inserted = 0;
        var skipped = 0;
        foreach (var record in records)
        {
            var code = record.Code.Trim().ToLowerInvariant();
            if (await dbContext.Languages.AnyAsync(language => language.Code == code, cancellationToken))
            {
                skipped++;
                continue;
            }

            dbContext.Languages.Add(Language.Create(record.Code, record.Name, record.IsRtl));
            inserted++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded localization reference data: inserted {InsertedCount}, skipped {SkippedCount}.",
            inserted, skipped);
        return new SeedModuleResult(inserted, skipped);
    }
}
