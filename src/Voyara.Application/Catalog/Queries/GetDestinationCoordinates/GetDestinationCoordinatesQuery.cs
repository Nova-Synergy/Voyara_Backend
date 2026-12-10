using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Catalog.Queries.GetDestinationCoordinates;

/// <summary>Gets the coordinates of a published destination (F21-01).</summary>
public sealed record GetDestinationCoordinatesQuery(Guid DestinationId, string? Language = null)
    : ICachedQuery<DestinationCoordinatesResponse>
{
    /// <inheritdoc />
    public string CacheKey => $"destinations:coordinates:{DestinationId}:{Language?.Trim().ToLowerInvariant()}";

    /// <inheritdoc />
    public TimeSpan? Expiration => TimeSpan.FromMinutes(10);

    /// <inheritdoc />
    public IReadOnlyCollection<string> Tags => new[] { "destinations" };
}
