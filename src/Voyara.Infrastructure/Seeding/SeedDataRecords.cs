namespace Voyara.Infrastructure.Seeding;

internal sealed class LanguageSeedRecord
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required bool IsRtl { get; init; }
}

internal sealed class CountrySeedRecord
{
    public required string IsoCode { get; init; }
    public required string DefaultCurrency { get; init; }
    public required string TimeZone { get; init; }
}

internal sealed class CitySeedRecord
{
    public required Guid Id { get; init; }
    public required string CountryIsoCode { get; init; }
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
}

internal sealed class CategorySeedRecord
{
    public required Guid Id { get; init; }
    public required string Code { get; init; }
    public required string Icon { get; init; }
}

internal sealed class DestinationSeedRecord
{
    public required Guid Id { get; init; }
    public required Guid CityId { get; init; }
    public required string CategoryCode { get; init; }
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
    public required int EstimatedVisitMinutes { get; init; }
    public List<string> Images { get; init; } = [];
    public required List<DestinationTranslationSeedRecord> Translations { get; init; }
}

internal sealed class DestinationTranslationSeedRecord
{
    public required string LanguageCode { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public string? CultureNotes { get; init; }
}
