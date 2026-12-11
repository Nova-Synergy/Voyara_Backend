using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Catalog.Queries.GetNearbyDestinations;

/// <summary>Gets published destinations within a radius of a point, nearest first (F21-03).</summary>
public sealed record GetNearbyDestinationsQuery(
    double Latitude,
    double Longitude,
    double RadiusKm,
    Guid? CategoryId = null,
    Guid? CityId = null,
    double? MinRating = null,
    string? Language = null,
    int Limit = 200) : IQuery<MapDestinationsResponse>
{
    /// <summary>Largest radius a request may use, in kilometres.</summary>
    public const double MaxRadiusKm = 500;
}
