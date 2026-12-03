using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.Geography;
using Voyara.Domain.Entities.Localization;

namespace Voyara.Application.Catalog;

/// <summary>
/// Decides which persisted changes can alter a cached destination search result, so that the
/// <see cref="CatalogCacheTags.Destinations"/> tag is cleared for exactly those changes and no others.
/// </summary>
/// <remarks>
/// A change matters when it touches something the search shows (name, description, location, rating, price, cover
/// image), filters on (city, country, category, status, price, rating), sorts by (popularity, rating, name, creation
/// time) or uses to decide visibility (published/archived/deleted destination, active city, active country). Other
/// columns (audit stamps, culture notes, opening hours, ...) do not matter. A null property set means every change of
/// that entity matters.
/// </remarks>
public static class DestinationSearchCacheRules
{
    private static readonly IReadOnlyDictionary<Type, IReadOnlySet<string>?> RelevantProperties =
        new Dictionary<Type, IReadOnlySet<string>?>
        {
            [typeof(Destination)] = new HashSet<string>
            {
                nameof(Destination.Status),
                nameof(Destination.CityId),
                nameof(Destination.CategoryId),
                nameof(Destination.Location),
                nameof(Destination.AverageRating),
                nameof(Destination.ReviewCount),
                nameof(Destination.PopularityScore),
                nameof(Destination.CreatedAt),
                nameof(Destination.IsDeleted)
            },
            [typeof(DestinationTranslation)] = new HashSet<string>
            {
                nameof(DestinationTranslation.Name),
                nameof(DestinationTranslation.Description)
            },
            [typeof(TicketPrice)] = null,
            [typeof(DestinationImage)] = new HashSet<string>
            {
                nameof(DestinationImage.Url),
                nameof(DestinationImage.IsCover),
                nameof(DestinationImage.SortOrder)
            },
            [typeof(City)] = new HashSet<string>
            {
                nameof(City.IsActive),
                nameof(City.IsDeleted)
            },
            [typeof(Country)] = new HashSet<string>
            {
                nameof(Country.IsActive),
                nameof(Country.IsDeleted)
            }
        };

    /// <summary>The entity types whose changes can affect search results.</summary>
    public static IReadOnlyCollection<Type> TrackedEntityTypes => RelevantProperties.Keys.ToArray();

    /// <summary>The property names of <paramref name="entityType"/> that matter when they are modified (null: all).</summary>
    public static IReadOnlySet<string>? RelevantPropertiesOf(Type entityType)
        => RelevantProperties.TryGetValue(entityType, out var properties) ? properties : null;

    /// <summary>
    /// True when adding, deleting or modifying the entity can change a search result.
    /// </summary>
    /// <param name="entityType">The persisted entity type (for an owned value such as a price, its owner).</param>
    /// <param name="isModification">True for an update; false for an insert or a delete (which always matter).</param>
    /// <param name="modifiedProperties">The names of the modified properties (only used for updates).</param>
    public static bool AffectsSearchResults(
        Type entityType,
        bool isModification,
        IEnumerable<string> modifiedProperties)
    {
        if (!RelevantProperties.TryGetValue(entityType, out var relevant))
        {
            return false;
        }

        if (!isModification || relevant is null)
        {
            return true;
        }

        return modifiedProperties.Any(relevant.Contains);
    }
}
