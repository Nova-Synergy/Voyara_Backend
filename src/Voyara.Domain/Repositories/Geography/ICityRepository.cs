
using Voyara.Domain.Entities.Geography;

namespace Voyara.Domain.Repositories.Geography;

/// <summary>
/// Provides read-side access to cities.
/// Cities are created and changed only through Country.
/// </summary>
public interface ICityRepository
{
    Task<IReadOnlyList<City>> GetAllAsync(
        int? countryId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a city with its country, or null when it does not exist.
    /// </summary>
    Task<City?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
