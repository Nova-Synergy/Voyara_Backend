using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Voyara.Application.OfflineInformation;

namespace Voyara.Api.Contracts.Offline;

/// <summary>Query-string options that decide what an offline response contains.</summary>
public sealed class OfflineFilterRequest
{
    /// <summary>Sections to include: rules, transport, safety, embassies, articles. Omit for all. Repeat or comma-separate.</summary>
    public string[]? Sections { get; set; }

    /// <summary>Rule types to keep, for example DressCode. Omit for all. Repeat or comma-separate.</summary>
    public string[]? RuleTypes { get; set; }

    /// <summary>Keeps only official rules.</summary>

    [property: JsonRequired]
    public bool OfficialRulesOnly { get; set; }

    /// <summary>Keeps only embassies that represent this nationality (two-letter code).</summary>
    public string? Nationality { get; set; }

    /// <summary>Keeps only embassies in this country (two-letter code); packages default to the destinations' countries.</summary>
    public string? HostCountry { get; set; }

    /// <summary>Keeps only articles of this topic.</summary>
    public string? Topic { get; set; }

    /// <summary>Preferred language (for example ar); the Accept-Language header is also honoured.</summary>
    public string? Lang { get; set; }

    /// <summary>Converts the request to an application filter.</summary>
    public OfflineInfoFilter ToFilter()
        => new(Sections, RuleTypes, OfficialRulesOnly, Nationality, HostCountry, Topic);
}
