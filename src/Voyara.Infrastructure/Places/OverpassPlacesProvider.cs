using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Voyara.Application.Abstractions;
using Voyara.Application.Places;

namespace Voyara.Infrastructure.Places;

/// <summary>
/// Reads places from OpenStreetMap through the Overpass API. Answers are cached and concurrent requests are
/// limited, to respect the public server's fair-use policy.
/// </summary>
public sealed class OverpassPlacesProvider : IPlacesProvider
{
    public const string ClientName = "overpass";

    private const int MaxElementsPerCategory = 1000;
    private static readonly TimeSpan SlotWait = TimeSpan.FromSeconds(10);

    // The public instance allows only a couple of simultaneous queries per IP address.
    private static readonly SemaphoreSlim Slots = new(2, 2);

    // OpenStreetMap tags per category. A null value list means "any value of this key".
    private static readonly (string Category, string Key, string[]? Values)[] TagRules =
    [
        (PlaceCategories.Police, "amenity", ["police"]),
        (PlaceCategories.Pharmacy, "amenity", ["pharmacy"]),
        (PlaceCategories.Hospital, "amenity", ["hospital"]),
        (PlaceCategories.Clinic, "amenity", ["clinic", "doctors"]),
        (PlaceCategories.Dining, "amenity", ["restaurant", "cafe", "fast_food"]),
        (PlaceCategories.Hotel, "tourism", ["hotel"]),
        (PlaceCategories.Landmark, "tourism", ["attraction", "museum"]),
        (PlaceCategories.Landmark, "historic", null),
        (PlaceCategories.Transit, "highway", ["bus_stop"]),
        (PlaceCategories.Transit, "railway", ["station"]),
        (PlaceCategories.Transit, "public_transport", ["station"]),
        (PlaceCategories.Transit, "amenity", ["ferry_terminal", "bus_station"]),
        (PlaceCategories.Money, "amenity", ["atm", "bank", "bureau_de_change"]),
    ];

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ICacheService _cache;
    private readonly IMemoryCache _memory;
    private readonly OverpassOptions _options;
    private readonly ILogger<OverpassPlacesProvider> _logger;

    public OverpassPlacesProvider(
        IHttpClientFactory httpClientFactory,
        ICacheService cache,
        IMemoryCache memory,
        IOptions<OverpassOptions> options,
        ILogger<OverpassPlacesProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _memory = memory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ExternalPlace>?> FindAsync(
        double latitude,
        double longitude,
        double radiusKm,
        IReadOnlyCollection<string> categories,
        CancellationToken cancellationToken)
    {
        // Three decimals is about 100 m, so nearby users share one answer. The radius is widened to match.
        var lat = Math.Round(latitude, 3);
        var lng = Math.Round(longitude, 3);
        var radiusMeters = (int)Math.Ceiling(radiusKm * 1000) + 100;
        var wanted = categories.Order(StringComparer.Ordinal).ToArray();
        var key = string.Create(CultureInfo.InvariantCulture, $"places:overpass:v1:{lat}:{lng}:{radiusMeters}:{string.Join(',', wanted)}");

        if (_memory.TryGetValue(key, out IReadOnlyList<ExternalPlace>? cached))
            return cached;

        var shared = await _cache.GetAsync<List<ExternalPlace>>(key, cancellationToken);
        if (shared is not null)
            return shared;

        if (!await Slots.WaitAsync(SlotWait, cancellationToken))
            return null;

        try
        {
            // Another request may have fetched the same area while this one was waiting.
            if (_memory.TryGetValue(key, out cached))
                return cached;

            var fetched = await QueryAsync(BuildQuery(lat, lng, radiusMeters, wanted), wanted, cancellationToken);
            if (fetched is null)
                return null;

            var lifetime = TimeSpan.FromMinutes(Math.Max(1, _options.CacheMinutes));
            _memory.Set(key, (IReadOnlyList<ExternalPlace>)fetched, lifetime);
            await _cache.SetAsync(key, fetched, lifetime, cancellationToken: cancellationToken);
            return fetched;
        }
        finally
        {
            Slots.Release();
        }
    }

    private static string BuildQuery(double latitude, double longitude, int radiusMeters, string[] categories)
    {
        var around = string.Create(CultureInfo.InvariantCulture, $"(around:{radiusMeters},{latitude},{longitude})");
        var query = new StringBuilder("[out:json][timeout:20];");

        // One output statement per category, so a dense category cannot use up another one's limit.
        foreach (var category in categories)
        {
            query.Append('(');
            foreach (var rule in TagRules.Where(rule => rule.Category == category))
            {
                var tag = rule.Values switch
                {
                    null => $"[\"{rule.Key}\"]",
                    [var value] => $"[\"{rule.Key}\"=\"{value}\"]",
                    var values => $"[\"{rule.Key}\"~\"^({string.Join('|', values)})$\"]",
                };
                var named = category == PlaceCategories.Landmark ? "[\"name\"]" : string.Empty;
                query.Append("nwr").Append(tag).Append(named).Append(around).Append(';');
            }

            query.Append(");out center ").Append(MaxElementsPerCategory).Append(';');
        }

        return query.ToString();
    }

    private async Task<List<ExternalPlace>?> QueryAsync(string query, string[] categories, CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient(ClientName);
            using var content = new FormUrlEncodedContent([new KeyValuePair<string, string>("data", query)]);
            using var response = await client.PostAsync(_options.Url, content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Overpass returned HTTP {StatusCode}.", (int)response.StatusCode);
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = document.RootElement;

            // Overpass reports its own timeouts and memory limits with HTTP 200 and a "remark".
            if (root.TryGetProperty("remark", out var remark)
                && remark.GetString()?.Contains("runtime error", StringComparison.OrdinalIgnoreCase) == true)
            {
                _logger.LogWarning("Overpass query failed: {Remark}", remark.GetString());
                return null;
            }

            var places = new Dictionary<string, ExternalPlace>();
            foreach (var element in root.GetProperty("elements").EnumerateArray())
            {
                var place = ReadPlace(element, categories);
                if (place is not null)
                    places.TryAdd(place.Id, place);
            }

            return places.Values.ToList();
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException or KeyNotFoundException
                                   || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            _logger.LogWarning(ex, "Overpass request failed.");
            return null;
        }
    }

    private static ExternalPlace? ReadPlace(JsonElement element, string[] categories)
    {
        // Nodes carry their own coordinates; ways and relations carry a computed "center".
        var position = element.TryGetProperty("center", out var center) ? center : element;
        if (!position.TryGetProperty("lat", out var lat) || !position.TryGetProperty("lon", out var lon)
            || !element.TryGetProperty("tags", out var tags))
        {
            return null;
        }

        var category = TagRules
            .Where(rule => categories.Contains(rule.Category) && Tag(tags, rule.Key) is { } value
                           && (rule.Values is null || rule.Values.Contains(value)))
            .Select(rule => rule.Category)
            .FirstOrDefault();

        if (category is null || (category == PlaceCategories.Landmark && Tag(tags, "name") is null))
            return null;

        var street = string.Join(' ', new[] { Tag(tags, "addr:housenumber"), Tag(tags, "addr:street") }.Where(part => part is not null));
        var address = string.Join(", ", new[] { street, Tag(tags, "addr:city") }.Where(part => !string.IsNullOrEmpty(part)));

        return new ExternalPlace(
            $"{element.GetProperty("type").GetString()}/{element.GetProperty("id").GetInt64()}",
            category,
            lat.GetDouble(),
            lon.GetDouble(),
            Tag(tags, "name"),
            Tag(tags, "name:en"),
            Tag(tags, "name:ar"),
            Tag(tags, "addr:full") ?? (address.Length > 0 ? address : null),
            Tag(tags, "phone") ?? Tag(tags, "contact:phone"),
            Tag(tags, "opening_hours"));
    }

    private static string? Tag(JsonElement tags, string key)
        => tags.TryGetProperty(key, out var value) && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()
            : null;
}
