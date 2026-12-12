using Voyara.Application.Catalog.Queries.SearchDestinations;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.Community;
using Voyara.Domain.Enums;

namespace Voyara.Application.Community.DTOs;

/// <summary>
/// Represents a favorite destination returned to the client.
/// </summary>
public sealed record FavoriteResponse(
    Guid Id,
    Guid DestinationId,
    string? Name = null,
    string? CoverImageUrl = null,
    decimal? Price = null,
    string? Currency = null,
    FavoriteDestinationResponse? Destination = null)
{
    private const string CardLanguage = "en";
    private const int MaxImageUrlLength = 2048;

    /// <summary>
    /// Creates a response from a Favorite aggregate. The card data (name, cover image, ticket price) is read
    /// from the destination itself and validated, so a card never shows data that does not belong to the favorite
    /// or an image address the browser cannot load. Anything that is missing or invalid is returned as null.
    /// </summary>
    public static FavoriteResponse From(Favorite favorite, Destination? destination = null)
    {
        ArgumentNullException.ThrowIfNull(favorite);

        // A destination that is not the one the favorite points to must never leak its data into the card.
        if (destination is not null && destination.Id != favorite.DestinationId)
        {
            destination = null;
        }

        if (destination is null)
        {
            return new FavoriteResponse(favorite.Id, favorite.DestinationId);
        }

        var name = SelectName(destination);
        var imageUrl = SelectCoverImageUrl(destination.Images);
        var ticket = SelectTicketPrice(destination.TicketPrices);
        var amount = ticket?.Price.Amount;
        var currency = ticket?.Price.Currency;

        return new FavoriteResponse(
            favorite.Id,
            favorite.DestinationId,
            name,
            imageUrl,
            amount,
            currency,
            new FavoriteDestinationResponse(
                destination.Id,
                name,
                imageUrl,
                amount,
                currency));
    }

    /// <summary>
    /// Uses the same translation rule as the destination search (requested language, then English, then the
    /// lowest language code), so a favorite shows the same name as the destination everywhere else.
    /// </summary>
    private static string? SelectName(Destination destination)
    {
        var name = DestinationSummaryMapping
            .SelectTranslation(destination.Translations, CardLanguage)
            ?.Name;

        return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
    }

    /// <summary>
    /// Picks the cover from the destination's own gallery: the image marked as cover, otherwise the first one in
    /// gallery order. Only usable addresses are considered (absolute http or https, not too long), so an invalid
    /// cover falls back to the next valid image instead of producing a broken picture. Ties are resolved
    /// deterministically.
    /// </summary>
    private static string? SelectCoverImageUrl(IEnumerable<DestinationImage> images)
    {
        var cover = images
            .Select(image => new { image.IsCover, image.SortOrder, Url = NormalizeImageUrl(image.Url) })
            .Where(candidate => candidate.Url is not null)
            .OrderByDescending(candidate => candidate.IsCover)
            .ThenBy(candidate => candidate.SortOrder)
            .ThenBy(candidate => candidate.Url, StringComparer.Ordinal)
            .FirstOrDefault();

        return cover?.Url;
    }

    private static string? NormalizeImageUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var trimmed = url.Trim();
        if (trimmed.Length > MaxImageUrlLength)
        {
            return null;
        }

        return Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            ? trimmed
            : null;
    }

    /// <summary>
    /// Picks the adult ticket price, otherwise the first visitor type. Prices with a negative amount or without
    /// a currency are ignored, so the card never shows an amount without its currency.
    /// </summary>
    private static TicketPrice? SelectTicketPrice(IEnumerable<TicketPrice> prices)
    {
        var valid = prices
            .Where(price => price.Price is not null
                            && price.Price.Amount >= 0
                            && !string.IsNullOrWhiteSpace(price.Price.Currency))
            .ToList();

        return valid.FirstOrDefault(price => price.VisitorType == VisitorType.Adult)
               ?? valid.OrderBy(price => price.VisitorType).FirstOrDefault();
    }
}

/// <summary>
/// Contains the destination card data associated with a favorite.
/// </summary>
public sealed record FavoriteDestinationResponse(
    Guid Id,
    string? Name,
    string? CoverImageUrl,
    decimal? Price,
    string? Currency);
