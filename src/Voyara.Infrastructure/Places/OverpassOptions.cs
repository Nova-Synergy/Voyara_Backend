namespace Voyara.Infrastructure.Places;

/// <summary>Settings for the OpenStreetMap Overpass API (optional "Overpass" configuration section).</summary>
public sealed class OverpassOptions
{
    public const string SectionName = "Overpass";

    public string Url { get; set; } = "https://overpass-api.de/api/interpreter";

    /// <summary>The public Overpass servers require an identifying User-Agent.</summary>
    public string UserAgent { get; set; } = "Voyara/1.0 (travel website)";

    public int CacheMinutes { get; set; } = 60;

    public int TimeoutSeconds { get; set; } = 25;
}
