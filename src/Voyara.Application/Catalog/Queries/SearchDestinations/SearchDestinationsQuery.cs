using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;
using Voyara.Application.Localization.Services;

namespace Voyara.Application.Catalog.Queries.SearchDestinations;

/// <summary>Searches destinations with paging; cached per language and invalidated by tag.</summary>
/// <param name="SearchTerm">Text to look for in the translations.</param>
/// <param name="Page">Page number, starting at 1.</param>
/// <param name="PageSize">Number of items per page.</param>
/// <param name="Languages">Preferred language codes, most preferred first.</param>
public sealed record SearchDestinationsQuery(
    string? SearchTerm,
    int Page,
    int PageSize,
    IReadOnlyList<string>? Languages = null)
    : ICachedQuery<PagedResult<DestinationResponse>>
{
    /// <inheritdoc />
    public string CacheKey
        => $"destinations:search:{SearchTerm?.Trim().ToLowerInvariant()}:{Page}:{PageSize}"
           + $":lang:{string.Join(',', LanguagePreferences.Expand(Languages))}";

    /// <inheritdoc />
    public TimeSpan? Expiration => TimeSpan.FromMinutes(5);

    /// <inheritdoc />
    public IReadOnlyCollection<string> Tags => new[] { "destinations" };
}
