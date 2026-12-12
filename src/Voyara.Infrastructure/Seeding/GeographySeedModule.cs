using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Voyara.Domain.Entities.Geography;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Seeding;

/// <summary>Seeds countries before their dependent cities.</summary>
public sealed class GeographySeedModule(
    IJsonSeedDataLoader jsonLoader,
    ILogger<GeographySeedModule> logger) : IDatabaseSeedModule
{
    public string Name => "Geography";
    public int Order => 20;

    public async Task<SeedModuleResult> SeedAsync(
        VoyaraDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        var countries = await jsonLoader.LoadAsync<CountrySeedRecord>(
            Path.Combine("Geography", "countries.json"), cancellationToken: cancellationToken);
        var cities = await jsonLoader.LoadAsync<CitySeedRecord>(
            Path.Combine("Geography", "cities.json"), cancellationToken: cancellationToken);
        SeedDataEntityKey.EnsureUnique(
            countries, record => record.IsoCode.Trim().ToUpperInvariant(), "Geography/countries.json");
        SeedDataEntityKey.EnsureUnique(cities, record => record.Id, "Geography/cities.json");

        var inserted = 0;
        var skipped = 0;
        foreach (var record in countries)
        {
            var isoCode = record.IsoCode.Trim().ToUpperInvariant();
            if (await dbContext.Countries.AnyAsync(country => country.IsoCode == isoCode, cancellationToken))
            {
                skipped++;
                continue;
            }

            dbContext.Countries.Add(Country.Create(isoCode, record.DefaultCurrency, record.TimeZone));
            inserted++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var record in cities)
        {
            if (record.Id == Guid.Empty)
            {
                throw new InvalidDataException("Geography/cities.json contains an empty city identifier.");
            }

            if (await dbContext.Cities.AnyAsync(city => city.Id == record.Id, cancellationToken))
            {
                skipped++;
                continue;
            }

            var countryCode = record.CountryIsoCode.Trim().ToUpperInvariant();
            var country = await dbContext.Countries.SingleOrDefaultAsync(
                item => item.IsoCode == countryCode, cancellationToken);
            if (country is null)
            {
                throw new InvalidDataException(
                    $"Geography/cities.json references country '{countryCode}', which does not exist.");
            }

            var city = country.AddCity(record.Latitude, record.Longitude);
            SeedDataEntityKey.SetGuidId(dbContext, city, record.Id);
            dbContext.Cities.Add(city);
            inserted++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded geography data: inserted {InsertedCount}, skipped {SkippedCount}.",
            inserted, skipped);
        return new SeedModuleResult(inserted, skipped);
    }
}
