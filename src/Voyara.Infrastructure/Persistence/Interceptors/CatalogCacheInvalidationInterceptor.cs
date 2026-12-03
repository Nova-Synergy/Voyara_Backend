using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Voyara.Application.Abstractions;
using Voyara.Application.Catalog;

namespace Voyara.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Clears the cached destination search results after a save that changed something the search depends on (see
/// <see cref="DestinationSearchCacheRules"/>). Hooking the persistence layer covers every code path that changes the
/// catalog, current and future, without each command handler having to remember to invalidate the cache.
/// </summary>
/// <remarks>
/// The tag is cleared right after the changes are written, which for commands is just before the pipeline's
/// transaction commits; a search running in that short window can re-cache the old data, which then lives at most
/// until the cache entry expires. A failure to reach the cache is logged and does not fail the request.
/// </remarks>
public sealed class CatalogCacheInvalidationInterceptor : SaveChangesInterceptor
{
    private readonly ICacheService _cache;
    private readonly ILogger<CatalogCacheInvalidationInterceptor> _logger;
    private bool _invalidate;

    public CatalogCacheInvalidationInterceptor(
        ICacheService cache,
        ILogger<CatalogCacheInvalidationInterceptor> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        _invalidate = AffectsSearchResults(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        _invalidate = AffectsSearchResults(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        InvalidateAsync(CancellationToken.None).GetAwaiter().GetResult();
        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        await InvalidateAsync(cancellationToken);
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    private async Task InvalidateAsync(CancellationToken cancellationToken)
    {
        if (!_invalidate)
        {
            return;
        }

        _invalidate = false;

        try
        {
            await _cache.RemoveByTagAsync(CatalogCacheTags.Destinations, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Could not clear the '{Tag}' cache tag; cached search results may be stale until they expire.",
                CatalogCacheTags.Destinations);
        }
    }

    private static bool AffectsSearchResults(DbContext? context)
        => context is not null && context.ChangeTracker.Entries().Any(IsRelevant);

    private static bool IsRelevant(EntityEntry entry)
    {
        if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            return false;
        }

        // An owned value (a ticket price's amount and currency) changes through its own entry: judge it by its owner.
        var entityType = entry.Metadata.FindOwnership()?.PrincipalEntityType.ClrType ?? entry.Metadata.ClrType;
        var isModification = entry.State == EntityState.Modified;

        var modifiedProperties = isModification
            ? entry.Properties.Where(property => property.IsModified).Select(property => property.Metadata.Name)
            : Enumerable.Empty<string>();

        return DestinationSearchCacheRules.AffectsSearchResults(entityType, isModification, modifiedProperties);
    }
}
