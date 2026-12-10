# F21 Interactive Map

No F21 code existed in the repo, so it was added (nothing was rebuilt). Only published destinations are exposed.

| Task | Endpoint | Query |
|---|---|---|
| F21-01 coordinates | `GET /api/v1/destinations/{id}/coordinates?language=` | GetDestinationCoordinatesQuery (cached, tag "destinations") |
| F21-02 map destinations | `GET /api/v1/map/destinations?minLatitude&minLongitude&maxLatitude&maxLongitude&limit` | GetMapDestinationsQuery |
| F21-03 location filtering | same endpoint + `categoryId`, `cityId`, `minRating`; and `GET /api/v1/map/destinations/nearby?latitude&longitude&radiusKm` (nearest first, with distanceKm, max 500 km) | GetNearbyDestinationsQuery |
| F21-04 endpoints | `MapController`, `DestinationsController.GetCoordinates` | |

Rules: viewport with minLongitude > maxLongitude crosses the antimeridian; limit default 200, max 500; response has `isTruncated`; name uses `language`, then en, then the first translation.

## Changes the migration needs (Destination mapping)
- `Destination.Location` is now an owned type with plain `Latitude` / `Longitude` float columns and an index on both. Before, it was a PostGIS `geometry(Point,4326)` with a gist index, which SQL Server cannot create, and EF cannot translate LINQ over a converted value object.
- Concurrency token `xmin` (PostgreSQL only) replaced by a `RowVersion` rowversion column.
- Station and PlaceSuggestion column type `geometry(Point,4326)` -> `geography`; AuditLog `jsonb` -> `nvarchar(max)`.

## Still blocking `migrations add` (not F21, not touched)
Country.cs (NormalizeLetters), Destination.cs convenience Create (Guid vs int), Country.IsCode vs CountryConfiguration.IsoCode, GuideExpertise.Category, GuideProfile.CityId Guid vs City.Id int, missing DestinationRepository class (DestinationRepository.cs contains CategoryRepository), empty IDestinationRepository, and about 40 Application/Infrastructure errors. After they are fixed run the commands in docs/identity-review-followup.md.
