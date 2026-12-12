using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.Localization;
using Voyara.Domain.Enums;
using Voyara.Domain.ValueObjects;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Seeding;

/// <summary>Seeds destination categories and published destinations after geography and localization.</summary>
public sealed class CatalogSeedModule(
    IJsonSeedDataLoader jsonLoader,
    ILogger<CatalogSeedModule> logger) : IDatabaseSeedModule
{
    public string Name => "Catalog";
    public int Order => 30;

    public async Task<SeedModuleResult> SeedAsync(
        VoyaraDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var categories = await jsonLoader.LoadAsync<CategorySeedRecord>(
            Path.Combine("Catalog", "categories.json"), cancellationToken: cancellationToken);
        var destinations = await jsonLoader.LoadAsync<DestinationSeedRecord>(
            Path.Combine("Catalog", "destinations.json"), cancellationToken: cancellationToken);
        SeedDataEntityKey.EnsureUnique(
            categories, record => record.Code.Trim().ToLowerInvariant(), "Catalog/categories.json");
        SeedDataEntityKey.EnsureUnique(categories, record => record.Id, "Catalog/categories.json");
        SeedDataEntityKey.EnsureUnique(destinations, record => record.Id, "Catalog/destinations.json");

        var inserted = 0;
        var skipped = 0;
        foreach (var record in categories)
        {
            if (record.Id == Guid.Empty)
            {
                throw new InvalidDataException("Catalog/categories.json contains an empty category identifier.");
            }

            var categoryCode = record.Code.Trim().ToLowerInvariant();
            if (await dbContext.Categories.AnyAsync(category => category.Code == categoryCode, cancellationToken))
            {
                skipped++;
                continue;
            }

            var category = Category.Create(categoryCode, record.Icon);
            category.Activate();
            SeedDataEntityKey.SetGuidId(dbContext, category, record.Id);
            dbContext.Categories.Add(category);
            inserted++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var record in destinations)
        {
            if (record.Id == Guid.Empty)
            {
                throw new InvalidDataException("Catalog/destinations.json contains an empty destination identifier.");
            }

            var existingDestination = await dbContext.Destinations
                .Include(destination => destination.Images)
                .FirstOrDefaultAsync(destination => destination.Id == record.Id, cancellationToken);
            if (existingDestination is not null)
            {
                if (existingDestination.Status != DestinationStatus.Archived)
                {
                    foreach (var imageUrl in record.Images)
                    {
                        if (!existingDestination.Images.Any(image =>
                                string.Equals(image.Url, imageUrl, StringComparison.OrdinalIgnoreCase)))
                        {
                            existingDestination.AddImage(imageUrl);
                        }
                    }

                    var seededImageUrls = record.Images.ToHashSet(StringComparer.OrdinalIgnoreCase);
                    if (existingDestination.Images.Count == seededImageUrls.Count
                        && existingDestination.Images.All(image => seededImageUrls.Contains(image.Url))
                        && record.Images.Count > 0)
                    {
                        var seedCover = existingDestination.Images.FirstOrDefault(image =>
                            string.Equals(image.Url, record.Images[0], StringComparison.OrdinalIgnoreCase));
                        if (seedCover is not null && !seedCover.IsCover)
                        {
                            existingDestination.SetCoverImage(seedCover.Id);
                        }
                    }
                }

                skipped++;
                continue;
            }

            if (record.Translations.Count == 0)
            {
                throw new InvalidDataException(
                    $"Destination '{record.Id}' has no translations in Catalog/destinations.json.");
            }
            SeedDataEntityKey.EnsureUnique(
                record.Translations,
                translation => translation.LanguageCode.Trim().ToLowerInvariant(),
                $"Catalog/destinations.json destination '{record.Id}' translations");

            var cityExists = await dbContext.Cities.AnyAsync(city => city.Id == record.CityId, cancellationToken);
            var categoryCode = record.CategoryCode.Trim().ToLowerInvariant();
            var category = await dbContext.Categories.SingleOrDefaultAsync(
                item => item.Code == categoryCode, cancellationToken);
            if (!cityExists || category is null)
            {
                throw new InvalidDataException(
                    $"Destination '{record.Id}' references a missing city or category.");
            }

            foreach (var translation in record.Translations)
            {
                if (!await dbContext.Languages.AnyAsync(
                        language => language.Code == translation.LanguageCode.Trim().ToLowerInvariant(),
                        cancellationToken))
                {
                    throw new InvalidDataException(
                        $"Destination '{record.Id}' references unsupported language '{translation.LanguageCode}'.");
                }
            }

            var locationResult = GeoPoint.Create(record.Latitude, record.Longitude);
            if (!locationResult.IsSuccess)
            {
                throw new InvalidDataException(
                    $"Destination '{record.Id}' has invalid coordinates: {locationResult.Error.Description}");
            }

            var destination = Destination.Create(
                locationResult.Value,
                record.CityId,
                category.Id,
                record.EstimatedVisitMinutes,
                record.Translations[0].LanguageCode,
                record.Translations[0].Name,
                record.Translations[0].Description,
                record.Translations[0].CultureNotes);

            foreach (var translation in record.Translations.Skip(1))
            {
                destination.SetTranslation(
                    translation.LanguageCode,
                    translation.Name,
                    translation.Description,
                    translation.CultureNotes);
            }

            foreach (var image in record.Images)
            {
                destination.AddImage(image);
            }

            destination.Publish(DateTimeOffset.UtcNow);
            SeedDataEntityKey.SetGuidId(dbContext, destination, record.Id);
            dbContext.Destinations.Add(destination);
            inserted++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded catalog data: inserted {InsertedCount}, skipped {SkippedCount}.",
            inserted, skipped);
        return new SeedModuleResult(inserted, skipped);
    }
}
