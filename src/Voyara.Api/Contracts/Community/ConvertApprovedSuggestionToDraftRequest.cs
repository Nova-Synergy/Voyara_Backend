using System.Text.Json.Serialization;

public sealed record ConvertApprovedSuggestionToDraftRequest(
    [property: JsonRequired] Guid CityId,
    [property: JsonRequired] Guid CategoryId,
    [property: JsonRequired] int EstimatedVisitMinutes);