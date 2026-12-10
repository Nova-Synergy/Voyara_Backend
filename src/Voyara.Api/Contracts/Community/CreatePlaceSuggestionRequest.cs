namespace Voyara.Api.Contracts.Community;

/// <summary>Tourist supplied details for a proposed place.</summary>
public sealed record CreatePlaceSuggestionRequest(
    string Name,
    string Description,
    double Latitude,
    double Longitude,
    string Reason);
