using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Catalog.Commands.CreateDestination;

/// <summary>Creates a Draft destination in an existing, active city and category.</summary>
/// <param name="Name">Name of the destination (in the default language, English).</param>
/// <param name="Description">Optional description.</param>
/// <param name="Latitude">Latitude in degrees (-90 to 90).</param>
/// <param name="Longitude">Longitude in degrees (-180 to 180).</param>
/// <param name="CityId">The city the destination is located in; it and its country must be active.</param>
/// <param name="CategoryId">The category of the destination; it must be active.</param>
/// <param name="EstimatedVisitMinutes">Typical visit duration in minutes (1 to 1440).</param>
public sealed record CreateDestinationCommand(
    string Name,
    string? Description,
    double Latitude,
    double Longitude,
    int CityId,
    Guid CategoryId,
    int EstimatedVisitMinutes)
    : ICommand<Guid>;
