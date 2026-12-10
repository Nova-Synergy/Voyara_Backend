using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Community.Commands.ConvertApprovedSuggestionToDraft;

/// <summary>Creates a catalog draft from an approved suggestion using admin-selected catalog metadata.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record ConvertApprovedSuggestionToDraftCommand(
    Guid SuggestionId,
    Guid CityId,
    Guid CategoryId,
    int EstimatedVisitMinutes) : ICommand<Guid>;
