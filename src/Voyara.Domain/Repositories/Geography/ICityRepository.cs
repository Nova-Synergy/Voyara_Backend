using Voyara.Domain.Entities.Geography;

namespace Voyara.Domain.Repositories.Geography;

/// <summary>
/// Read-side lookups for <see cref="City"/>. Cities are created and changed only through
/// <see cref="Country"/>, so this contract has no add/update operations.
/// </summary>
public interface ICityRepository
{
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