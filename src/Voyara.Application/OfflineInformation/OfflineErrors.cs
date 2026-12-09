using Voyara.SharedKernel.Results;

namespace Voyara.Application.OfflineInformation;

/// <summary>Expected errors of the offline information feature.</summary>
public static class OfflineErrors
{
    /// <summary>A section name in the filter is unknown.</summary>
    /// <param name="value">The unknown name.</param>
    public static Error InvalidSection(string value) => Error.Validation(
        "Offline.InvalidSection",
        $"Unknown section '{value}'. Use: {string.Join(", ", OfflineSectionNames.Tokens)}.");

    /// <summary>A rule type in the filter is unknown.</summary>
    /// <param name="value">The unknown value.</param>
    public static Error InvalidRuleType(string value) => Error.Validation(
        "Offline.InvalidRuleType",
        $"Unknown rule type '{value}'. Use: {string.Join(", ", Enum.GetNames<Voyara.Domain.Enums.RuleType>())}.");

    /// <summary>A country code in the filter is not a two-letter code.</summary>
    /// <param name="name">The name of the filter field.</param>
    public static Error InvalidCountryCode(string name) => Error.Validation(
        "Offline.InvalidCountryCode", $"{name} must be a two-letter country code.");

    /// <summary>No destination was requested.</summary>
    public static Error NoDestinations => Error.Validation(
        "Offline.NoDestinations", "At least one destination is required.");

    /// <summary>Too many destinations were requested for one package.</summary>
    /// <param name="max">The maximum allowed.</param>
    public static Error TooManyDestinations(int max) => Error.Validation(
        "Offline.TooManyDestinations", $"A package can contain at most {max} destinations.");

    /// <summary>The journey has no stops, so there is nothing to package.</summary>
    public static Error EmptyJourney => Error.Validation(
        "Offline.EmptyJourney", "The journey has no destinations to package.");

    /// <summary>A destination does not exist or is not published.</summary>
    /// <param name="id">The destination identifier.</param>
    public static Error DestinationNotFound(Guid id) => Error.NotFound(
        "Destination.NotFound", $"Destination '{id}' was not found or is not published.");

    /// <summary>None of the requested destinations exists or is published.</summary>
    public static Error NoPublishedDestinations => Error.NotFound(
        "Offline.DestinationsNotFound", "None of the requested destinations was found or is published.");
}
