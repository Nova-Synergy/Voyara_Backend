namespace Voyara.Api.Contracts.Community;

/// <summary>Updated details for a pending place suggestion.</summary>
public sealed record UpdatePlaceSuggestionRequest(
    string Name,
    string Description,
    double Latitude,
    double Longitude,
    string Reason);
