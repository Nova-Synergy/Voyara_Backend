
using System.Text.Json.Serialization;

namespace Voyara.Api.Contracts.Community;

/// <summary>
/// Represents a request to convert an approved community suggestion into a draft destination.
/// </summary>
/// <param name="CityId">The identifier of the city associated with the destination.</param>
/// <param name="CategoryId">The identifier of the destination category.</param>
/// <param name="EstimatedVisitMinutes">The estimated duration of the visit in minutes.</param>
public sealed record ConvertApprovedSuggestionToDraftRequest
(
    [property: JsonRequired] Guid CityId,
    [property: JsonRequired] Guid CategoryId,
    [property: JsonRequired] int EstimatedVisitMinutes
);
