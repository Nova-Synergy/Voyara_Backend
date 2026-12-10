using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Catalog.Commands.CreateDestination;

/// <summary>Creates a destination in Draft status; returns the destination identifier.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record CreateDestinationCommand(
    Guid CityId,
    Guid CategoryId,
    int EstimatedVisitMinutes,
    string LanguageCode,
    string Name,
    string? Description,
    string? CultureNotes,
    double Latitude,
    double Longitude) : ICommand<Guid>;
