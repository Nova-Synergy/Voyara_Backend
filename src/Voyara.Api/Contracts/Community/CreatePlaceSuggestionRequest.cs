using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Voyara.Api.Contracts.Community;

/// <summary>Tourist supplied details for a proposed place.</summary>
public sealed record CreatePlaceSuggestionRequest(

    [property: JsonRequired] string Name,
    string Description,

    [property: JsonRequired] double Latitude,

    [property: JsonRequired] double Longitude,
    string Reason);
