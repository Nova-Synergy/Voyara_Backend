using System.ComponentModel.DataAnnotations;

namespace Voyara.Api.Contracts.Community;

/// <summary>Tourist supplied details for a proposed place.</summary>
public sealed record CreatePlaceSuggestionRequest(
   
    [Required] string Name,
    string Description,
  
    [Required]  double Latitude,
   
    [Required] double Longitude,
    string Reason);
