using Voyara.Application.Abstractions;

namespace Voyara.Application.Catalog.Map;

/// <summary>Distance and bounding-box helpers for map queries (WGS84, spherical approximation).</summary>
public static class GeoMath
{
    private const double EarthRadiusKm = 6371.0088;
    private const double KmPerDegreeLatitude = 111.32;

    /// <summary>Great-circle distance in kilometres.</summary>
    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                + Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * EarthRadiusKm * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    /// <summary>
    /// The smallest box that contains every point within <paramref name="radiusKm"/> of the centre.
    /// Near a pole, or when the box would span all longitudes, it covers every longitude.
    /// </summary>
    public static MapBounds BoundsAround(double latitude, double longitude, double radiusKm)
    {
        var dLat = radiusKm / KmPerDegreeLatitude;
        var minLat = Math.Max(-90, latitude - dLat);
        var maxLat = Math.Min(90, latitude + dLat);

        var cos = Math.Cos(ToRadians(Math.Max(Math.Abs(minLat), Math.Abs(maxLat))));
        if (cos < 1e-6)
            return new MapBounds(minLat, -180, maxLat, 180);

        var dLon = radiusKm / (KmPerDegreeLatitude * cos);
        if (dLon >= 180)
            return new MapBounds(minLat, -180, maxLat, 180);

        return new MapBounds(minLat, NormalizeLongitude(longitude - dLon), maxLat, NormalizeLongitude(longitude + dLon));
    }

    /// <summary>Wraps a longitude into [-180, 180].</summary>
    public static double NormalizeLongitude(double longitude)
    {
        var wrapped = ((longitude + 180) % 360 + 360) % 360 - 180;
       const double epsilon = 1e-10;

      return Math.Abs(wrapped - (-180)) < epsilon && longitude > 0
        ? 180
        : wrapped;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
}
