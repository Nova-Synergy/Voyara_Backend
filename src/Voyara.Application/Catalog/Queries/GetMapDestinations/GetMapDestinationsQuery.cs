using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Catalog.Queries.GetMapDestinations;

/// <summary>Gets the published destinations inside a map viewport, optionally filtered (F21-02, F21-03).</summary>
public sealed record GetMapDestinationsQuery(
    double MinLatitude,
    double MinLongitude,
    double MaxLatitude,
    double MaxLongitude,
    Guid? CategoryId = null,
    Guid? CityId = null,
    double? MinRating = null,
    string? Language = null,
    int Limit = 200) : IQuery<MapDestinationsResponse>
{
    /// <summary>Default number of markers returned.</summary>
    public const int DefaultLimit = 200;

    /// <summary>Largest number of markers a single request may return.</summary>
    public const int MaxLimit = 500;
}
