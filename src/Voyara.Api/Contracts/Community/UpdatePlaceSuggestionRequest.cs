using System.ComponentModel.DataAnnotations;

namespace Voyara.Api.Contracts.Community;

/// <summary>Updated details for a pending place suggestion.</summary>
public sealed record UpdatePlaceSuggestionRequest(
    string Name,
    string Description,
    
    [Required]double Latitude,
    
    [Required]double Longitude,
    string Reason);
