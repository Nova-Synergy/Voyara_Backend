using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Places.Queries.GetNearbyPlaces;

/// <summary>Finds services, dining, landmarks and transport around a position.</summary>
public sealed record GetNearbyPlacesQuery(
    double Latitude,
    double Longitude,
    double RadiusKm,
    string? Category = null) : IQuery<NearbyPlacesResponse>;
