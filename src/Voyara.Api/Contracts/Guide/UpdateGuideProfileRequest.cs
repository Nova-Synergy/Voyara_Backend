using System.ComponentModel.DataAnnotations;
using Voyara.Application.DTOs.Guide;

namespace Voyara.Api.Contracts.Guide
{
    /// <summary>Body of <c>PUT api/v1/guides/profile</c>; the city cannot be changed.</summary>
    public sealed record UpdateGuideProfileRequest(
        string Bio,
        string? PhotoUrl,
       
    [Required] int YearsOfExperience,
        IReadOnlyList<GuideLanguageInput> Languages,
        IReadOnlyList<int> ExpertiseCategoryIds,
        IReadOnlyList<GuideAvailabilityInput> Availability,
        IReadOnlyList<GuidePricingInput> Pricing
        );
}
