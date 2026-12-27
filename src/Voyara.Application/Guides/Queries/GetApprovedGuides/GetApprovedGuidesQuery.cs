using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;
using Voyara.Application.DTOs.Guide;
using Voyara.Domain.Enums;

namespace Voyara.Application.Guides.Queries.GetApprovedGuides;

/// <summary>
/// Public directory of approved guides. The price filter and price ordering use one price per guide in one
/// currency (default: USD): the given pricing unit, or else the session price (half day, then per hour,
/// then full day).
/// </summary>
public sealed record GetApprovedGuidesQuery(
    Guid? CityId,
    string? LanguageCode,
    int? ExpertiseCategoryId,
    decimal? MinRating,
    decimal? MinPrice,
    decimal? MaxPrice,
    PricingUnit? PricingUnit,
    string? Currency,
    int Page = 1,
    int PageSize = 10,
    int? MinReviewCount = null,
    GuideSortBy? SortBy = null) : IQuery<PagedResult<GuideListItemDto>>;
