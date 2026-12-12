using Voyara.Application.Abstractions;
using Voyara.Application.Catalog.Map;
using Voyara.Application.Catalog.Queries.GetDestinationCoordinates;
using Voyara.Application.Catalog.Queries.GetMapDestinations;
using Voyara.Application.Catalog.Queries.GetNearbyDestinations;
using Xunit;

namespace Voyara.Application.UnitTests.Catalog;

public sealed class MapQueryTests
{
    private sealed class FakeReader(params MapDestinationReadModel[] items) : IDestinationMapReader
    {
        public Task<MapDestinationReadModel?> GetPublishedByIdAsync(Guid id, CancellationToken ct)
            => Task.FromResult(items.FirstOrDefault(i => i.Id == id));

        public Task<IReadOnlyList<MapDestinationReadModel>> GetInBoundsAsync(
            MapBounds b, MapDestinationFilter f, int max, CancellationToken ct)
        {
            IEnumerable<MapDestinationReadModel> q = items.Where(i => i.Latitude >= b.MinLatitude && i.Latitude <= b.MaxLatitude);
            q = b.MinLongitude <= b.MaxLongitude
                ? q.Where(i => i.Longitude >= b.MinLongitude && i.Longitude <= b.MaxLongitude)
                : q.Where(i => i.Longitude >= b.MinLongitude || i.Longitude <= b.MaxLongitude);
            return Task.FromResult<IReadOnlyList<MapDestinationReadModel>>(q.OrderByDescending(i => i.PopularityScore).Take(max).ToList());
        }
    }

    private static MapDestinationReadModel Dest(string name, double lat, double lon, int pop = 1) =>
        new(Guid.NewGuid(), lat, lon, Guid.NewGuid(), Guid.NewGuid(), 4, 1, pop, null, [new MapDestinationName("en", name)]);

    [Fact]
    public async Task Coordinates_unknown_destination_is_not_found()
    {
        var result = await new GetDestinationCoordinatesQueryHandler(new FakeReader()).Handle(new(Guid.NewGuid()), TestContext.Current.CancellationToken);
        Assert.True(result.IsFailure);
        Assert.Equal("Destination.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task Viewport_marks_truncated_results()
    {
        var reader = new FakeReader(Dest("a", 1, 1, 3), Dest("b", 2, 2, 2), Dest("c", 3, 3, 1));
        var result = await new GetMapDestinationsQueryHandler(reader).Handle(new(0, 0, 10, 10, Limit: 2), TestContext.Current.CancellationToken);
        Assert.Equal(["a", "b"], result.Value.Items.Select(i => i.Name));
        Assert.True(result.Value.IsTruncated);
    }

    [Fact]
    public async Task Nearby_sorts_by_distance_and_drops_corners_of_the_box()
    {
        var near = Dest("near", 30.01, 31.0);
        var far = Dest("far", 30.0, 31.2);      // ~19 km east
        var corner = Dest("corner", 30.09, 31.09); // inside the box, ~13 km away
        var result = await new GetNearbyDestinationsQueryHandler(new FakeReader(far, corner, near))
            .Handle(new(30.0, 31.0, 15), TestContext.Current.CancellationToken);
        Assert.Equal(["near", "corner"], result.Value.Items.Select(i => i.Name));
        Assert.All(result.Value.Items, i => Assert.True(i.DistanceKm <= 15));
    }

    [Fact]
    public void Distance_between_cairo_and_alexandria_is_about_179_km()
        => Assert.InRange(GeoMath.DistanceKm(30.0444, 31.2357, 31.2001, 29.9187), 175, 183);

    [Fact]
    public void Bounds_near_a_pole_cover_every_longitude()
    {
        var b = GeoMath.BoundsAround(89.9, 10, 100);
        Assert.Equal((-180d, 180d), (b.MinLongitude, b.MaxLongitude));
    }

    [Fact]
    public void Bounds_across_the_antimeridian_wrap()
    {
        var b = GeoMath.BoundsAround(0, 179.9, 50);
        Assert.True(b.MinLongitude > b.MaxLongitude);
    }

    [Fact]
    public void Validators_reject_bad_input()
    {
        var map = new GetMapDestinationsQueryValidator();
        Assert.True(map.Validate(new GetMapDestinationsQuery(0, 0, 10, 10)).IsValid);
        Assert.False(map.Validate(new GetMapDestinationsQuery(10, 0, 0, 10)).IsValid);
        Assert.False(map.Validate(new GetMapDestinationsQuery(0, 0, 10, 10, Limit: 501)).IsValid);
        var nearby = new GetNearbyDestinationsQueryValidator();
        Assert.True(nearby.Validate(new GetNearbyDestinationsQuery(30, 31, 5)).IsValid);
        Assert.False(nearby.Validate(new GetNearbyDestinationsQuery(30, 31, 0)).IsValid);
        Assert.False(nearby.Validate(new GetNearbyDestinationsQuery(95, 31, 5)).IsValid);
    }
}
