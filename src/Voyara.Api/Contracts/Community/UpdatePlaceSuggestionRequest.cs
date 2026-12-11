using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Voyara.Api.Contracts.Community;

/// <summary>Updated details for a pending place suggestion.</summary>
public sealed record UpdatePlaceSuggestionRequest(
    string Name,
    string Description,

   [property: JsonRequired] double Latitude,

   [property: JsonRequired] double Longitude,
    string Reason);
