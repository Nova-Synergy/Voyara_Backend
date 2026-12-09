using Voyara.Domain.Enums;

namespace Voyara.Application.DTOs;

public sealed record AwarenessArticleResponse(
    Guid Id,
    string Title,
    string Body,
    string Topic,
    string Source,
    ContentStatus Status,
    DateTimeOffset? LastReviewedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);