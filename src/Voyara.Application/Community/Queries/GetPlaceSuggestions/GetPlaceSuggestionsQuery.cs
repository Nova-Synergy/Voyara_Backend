using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.Community.DTOs;
using Voyara.Application.DTOs;
using Voyara.Domain.Enums;

namespace Voyara.Application.Community.Queries.GetPlaceSuggestions;

/// <summary>Returns a page of active place suggestions for administrator review.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetPlaceSuggestionsQuery(
    SuggestionStatus? Status = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20) : IQuery<PagedResult<PlaceSuggestionResponse>>;
