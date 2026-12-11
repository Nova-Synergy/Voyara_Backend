using System.ComponentModel.DataAnnotations;

namespace Voyara.Api.Contracts.Community;

/// <summary>
/// Request to create a destination review.
/// </summary>
/// <param name="DestinationId">The unique identifier of the destination being reviewed.</param>
/// <param name="Rating">The numeric rating given to the destination.</param>
/// <param name="Text">The written review content describing the user's experience.</param>
/// <param name="VisitDate">The date the user visited the destination.</param>
public sealed record CreateReviewRequest(
    
    [Required]Guid DestinationId,
    
    [Required]int Rating,
    string Text,
    
    [Required]DateOnly VisitDate);