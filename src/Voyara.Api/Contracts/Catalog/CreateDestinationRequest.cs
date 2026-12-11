using System.ComponentModel.DataAnnotations;

namespace Voyara.Api.Contracts.Catalog;

/// <summary>Request body for creating a destination.</summary>
public sealed record CreateDestinationRequest(
   
    [Required] Guid CityId,
   
    [Required] Guid CategoryId,
    
    [Required]int EstimatedVisitMinutes,
    string LanguageCode,
    string Name,
    string? Description,
    string? CultureNotes,
    
    [Required]double Latitude,
    
    [Required]double Longitude);
