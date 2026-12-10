namespace Voyara.Api.Contracts.Community;

/// <summary>Catalog metadata selected by an administrator when creating a draft destination.</summary>
public sealed record ConvertApprovedSuggestionToDraftRequest(
    Guid CityId,
    Guid CategoryId,
    int EstimatedVisitMinutes);
