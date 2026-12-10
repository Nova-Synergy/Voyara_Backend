namespace Voyara.Application.DTOs;

public sealed record CityResponse(
    Guid Id,
    int CountryId,
    double Latitude,
    double Longitude,
    bool IsActive);
