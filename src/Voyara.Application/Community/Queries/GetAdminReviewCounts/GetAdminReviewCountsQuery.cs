using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Community.Queries.GetAdminReviewCounts;

public sealed record GetAdminReviewCountsQuery : IQuery<ReviewCountsResponse>;
