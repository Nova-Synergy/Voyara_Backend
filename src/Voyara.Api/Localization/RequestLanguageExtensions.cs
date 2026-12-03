using Voyara.Application.Localization.Services;

namespace Voyara.Api.Localization;

/// <summary>Reads the caller's language preferences from an HTTP request.</summary>
public static class RequestLanguageExtensions
{
    /// <summary>
    /// Returns the preferred languages, most preferred first: the explicit "lang" query value, then the
    /// Accept-Language header ordered by quality. Unusable values are ignored rather than rejected.
    /// </summary>
    /// <param name="request">The current request.</param>
    /// <param name="lang">Value of the "lang" query parameter, if any.</param>
    public static IReadOnlyList<string> GetPreferredLanguages(this HttpRequest request, string? lang)
    {
        var fromHeader = request.GetTypedHeaders().AcceptLanguage
            .Where(header => (header.Quality ?? 1) > 0)
            .OrderByDescending(header => header.Quality ?? 1)
            .Select(header => header.Value.Value);

        return LanguagePreferences.Normalize(fromHeader.Prepend(lang));
    }
}
