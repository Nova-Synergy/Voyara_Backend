using Voyara.Domain.Entities.Geography;

namespace Voyara.Domain.Repositories.Geography;

/// <summary>
/// Read-side lookups for <see cref="City"/>. Cities are created and changed only through
/// <see cref="Country"/>, so this contract has no add/update operations.
/// </summary>
public interface ICityRepository
{
    /// <summary>Lists cities, optionally of one country and/or only active or inactive ones.</summary>
    /// <param name="countryId">Only the cities of this country.</param>
    /// <param name="isActive">Only active (true) or inactive (false) cities.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<City>> GetAllAsync(
        int? countryId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);

    Task<City?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<City?> GetByIdWithCountryAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid cityId, CancellationToken cancellationToken = default);
}
