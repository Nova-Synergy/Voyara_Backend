using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Voyara.Api.Contracts.Community;

/// <summary>
/// Request to update an existing destination review.
/// </summary>
/// <param name="Rating">The updated numeric rating given to the destination.</param>
/// <param name="Text">The updated written review content describing the user's experience.</param>
/// <param name="VisitDate">The updated date the user visited the destination.</param>
public sealed record UpdateReviewRequest(

 [property: JsonRequired] int Rating,
    string Text,

   [property: JsonRequired] DateOnly VisitDate);