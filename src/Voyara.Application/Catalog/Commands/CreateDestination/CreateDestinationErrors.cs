using Voyara.SharedKernel.Results;

namespace Voyara.Application.Catalog.Commands.CreateDestination;

/// <summary>Errors returned when a destination is created.</summary>
public static class CreateDestinationErrors
{
    /// <summary>The category does not exist.</summary>
    public static Error CategoryNotFound(Guid categoryId) =>
        Error.NotFound("Destination.CategoryNotFound", $"Category '{categoryId}' was not found.");

    /// <summary>The category is deactivated.</summary>
    public static readonly Error CategoryInactive =
        Error.Validation("Destination.CategoryInactive", "The selected category is not active.");

    /// <summary>The city does not exist.</summary>
    public static Error CityNotFound(Guid cityId) =>
        Error.NotFound("Destination.CityNotFound", $"City '{cityId}' was not found.");

    /// <summary>The city, or the country it belongs to, is deactivated.</summary>
    public static readonly Error CityInactive =
        Error.Validation("Destination.CityInactive", "The selected city or its country is not active.");
}
