using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Voyara.Domain.Entities.Identity;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Seeding;

/// <summary>
/// Seeds the selectable tourist interests. The codes match the ones the front end shows on the onboarding and
/// profile pages; without them saving preferences fails with "Unknown interests".
/// </summary>
public sealed class InterestsSeedModule(ILogger<InterestsSeedModule> logger) : IDatabaseSeedModule
{
    private static readonly string[] Codes =
    [
        "history", "museums", "beaches", "adventure", "food", "shopping",
        "nature", "religious", "architecture", "nightlife", "culture"
    ];

    public string Name => "Interests";
    public int Order => 35;

    public async Task<SeedModuleResult> SeedAsync(
        VoyaraDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Set<Interest>()
            .Select(interest => interest.Code)
            .ToListAsync(cancellationToken);

        var inserted = 0;
        foreach (var code in Codes.Where(code => !existing.Contains(code)))
        {
            dbContext.Set<Interest>().Add(Interest.Create(code));
            inserted++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Seeded interests: inserted {InsertedCount}, skipped {SkippedCount}.", inserted, Codes.Length - inserted);
        return new SeedModuleResult(inserted, Codes.Length - inserted);
    }
}
