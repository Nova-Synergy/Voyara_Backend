using System.ComponentModel.DataAnnotations;

namespace Voyara.Api.Contracts.Community;

/// <summary>Catalog metadata selected by an administrator when creating a draft destination.</summary>
public sealed record ConvertApprovedSuggestionToDraftRequest(
   
    [Required] Guid CityId,
    
    [Required]Guid CategoryId,
   
    [Required] int EstimatedVisitMinutes);
