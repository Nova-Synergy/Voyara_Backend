using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Identity;
using Voyara.Domain.Entities.Identity;
using Voyara.Domain.Enums;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Seeding;

/// <summary>
/// Seeds two known sign-in accounts (a tourist and an administrator) for local development only.
/// It runs through <see cref="DatabaseSeeder"/>, which Program.cs invokes only when the environment is
/// Development. Existing accounts are never modified, so the module is safe to run on every start.
/// </summary>
public sealed class DevelopmentAccountsSeedModule(
    IPasswordHasher passwordHasher,
    ILogger<DevelopmentAccountsSeedModule> logger) : IDatabaseSeedModule
{
    private sealed record DevelopmentAccount(string FullName, string Email, string Password, string Role);

    private const string DefaultNationalityCode = "EG";
    private const string DefaultLanguage = "en";

    // Development-only credentials. Change these (or remove this module) before sharing the database.
    private static readonly DevelopmentAccount[] Accounts =
    [
        new("Ziad", "ziad@gmail.com", "Ziad@12345", Roles.Tourist),
        new("Admin", "admin@gmail.com", "Admin@12345", Roles.Admin)
    ];

    public string Name => "DevelopmentAccounts";
    public int Order => 40;

    public async Task<SeedModuleResult> SeedAsync(
        VoyaraDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var inserted = 0;
        var skipped = 0;

        foreach (var account in Accounts)
        {
            var email = account.Email.Trim().ToLowerInvariant();

            // Soft-deleted users are hidden by a query filter but still hold the unique e-mail index.
            var exists = await dbContext.Set<User>()
                .IgnoreQueryFilters()
                .AnyAsync(user => user.Email == email, cancellationToken);
            if (exists)
            {
                skipped++;
                continue;
            }

            var role = await dbContext.Set<Role>()
                .FirstOrDefaultAsync(r => r.Name == account.Role, cancellationToken);
            if (role is null)
            {
                role = Role.Create(account.Role);
                dbContext.Set<Role>().Add(role);
            }

            var user = User.Create(account.FullName, email, passwordHasher.Hash(account.Password));
            user.ConfirmEmail();
            user.AssignRole(role);
            if (account.Role == Roles.Tourist)
            {
                user.CreateTouristProfile(DefaultNationalityCode, DefaultLanguage, BudgetLevel.Standard);
            }

            dbContext.Set<User>().Add(user);
            inserted++;
        }

        // Tourists created before registration started creating profiles (and the seeded tourist from earlier runs)
        // have no profile, so /profile and the onboarding preferences answer 404 for them. Fill the gap.
        var withoutProfile = await dbContext.Set<User>()
            .Include(u => u.Roles)
            .Where(u => u.TouristProfile == null)
            .ToListAsync(cancellationToken);
        var backfilled = 0;
        foreach (var candidate in withoutProfile.Where(c => c.HasRole(Roles.Tourist)))
        {
            var profile = candidate.CreateTouristProfile(DefaultNationalityCode, DefaultLanguage, BudgetLevel.Standard);
            dbContext.Set<TouristProfile>().Add(profile);
            backfilled++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Seeded development accounts: inserted {InsertedCount}, skipped {SkippedCount}, tourist profiles backfilled {BackfilledCount}.",
            inserted, skipped, backfilled);
        return new SeedModuleResult(inserted, skipped);
    }
}
