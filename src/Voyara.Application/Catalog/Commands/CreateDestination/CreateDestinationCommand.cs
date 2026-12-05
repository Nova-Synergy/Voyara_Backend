using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Catalog.Commands.CreateDestination;

/// <summary>Creates a destination in Draft status; returns the destination identifier.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record CreateDestinationCommand(
    string Name,
    string? Description,
    double Latitude,
    double Longitude,
    Guid CityId,
    Guid CategoryId,
    int EstimatedVisitMinutes = 60)
    : ICommand<Guid>;
