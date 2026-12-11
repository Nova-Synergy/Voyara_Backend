namespace Voyara.Application.DTOs;

/// <summary>
/// Represents an image entry in a destination gallery.
/// </summary>
/// <param name="Id">The unique identifier of the destination image.</param>
/// <param name="Url">The URL of the image asset.</param>
/// <param name="SortOrder">The display order of the image within the gallery.</param>
/// <param name="IsCover">Indicates whether this image is used as the destination's cover image.</param>
public sealed record DestinationImageResponse(
    Guid Id,
    string Url,
    int SortOrder,
    bool IsCover);