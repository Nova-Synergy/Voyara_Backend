
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Voyara.Api.Contracts.Catalog;

/// <summary>
/// Request body for creating a destination.
/// </summary>
public sealed record CreateDestinationRequest(
    [property: Required]
    [property: JsonRequired]
    Guid CityId,

    [property: Required]
    [property: JsonRequired]
    Guid CategoryId,

    [property: Required]
    [property: JsonRequired]
    int EstimatedVisitMinutes,

    [property: Required]
    string LanguageCode,

    [property: Required]
    string Name,

    string? Description,

    string? CultureNotes,

    [property: Required]
    [property: JsonRequired]
    double Latitude,

    [property: Required]
    [property: JsonRequired]
    double Longitude
);
