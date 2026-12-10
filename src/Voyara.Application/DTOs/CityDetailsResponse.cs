namespace Voyara.Application.DTOs;

public sealed record CityDetailsResponse(
    Guid Id,
    int CountryId,
    string CountryIsoCode,
    double Latitude,
    double Longitude,
    bool IsActive);
