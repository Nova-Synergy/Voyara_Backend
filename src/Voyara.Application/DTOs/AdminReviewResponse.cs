namespace Voyara.Application.DTOs;

public sealed record AdminReviewResponse(
    Guid Id,
    int Rating,
    string Snippet,
    string Body,
    string AuthorName,
    Guid AuthorId,
    string Destination,
    string Region,
    DateTimeOffset? CreatedAt,
    string Status);
