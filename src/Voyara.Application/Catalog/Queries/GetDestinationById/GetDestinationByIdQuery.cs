using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;
using Voyara.Application.Localization.Services;

namespace Voyara.Application.Catalog.Queries.GetDestinationById;

/// <summary>Gets a single destination by identifier; cached per language and invalidated by tag.</summary>
/// <param name="DestinationId">Identifier of the destination.</param>
/// <param name="Languages">Preferred language codes, most preferred first.</param>
public sealed record GetDestinationByIdQuery(Guid DestinationId, IReadOnlyList<string>? Languages = null)
    : ICachedQuery<DestinationResponse>
{
    /// <inheritdoc />
    public string CacheKey
        => $"destinations:id:{DestinationId}:lang:{string.Join(',', LanguagePreferences.Expand(Languages))}";

    /// <inheritdoc />
    public TimeSpan? Expiration => TimeSpan.FromMinutes(5);

    /// <inheritdoc />
    public IReadOnlyCollection<string> Tags => new[] { "destinations" };
}
