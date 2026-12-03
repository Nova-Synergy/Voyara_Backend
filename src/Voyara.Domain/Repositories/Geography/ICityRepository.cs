using Voyara.Domain.Entities.Geography;

namespace Voyara.Domain.Repositories.Geography;

public interface ICityRepository
{
    Task<IReadOnlyList<City>> GetAllAsync(
        int? countryId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Read-side lookups for <see cref="City"/>. Cities are created and changed only through
    /// <see cref="Country"/>, so this contract has no add/update operations.
    /// </summary>
    public interface ICityRepository
    {
        Task<bool> ExistsAsync(Guid cityId, CancellationToken cancellationToken = default);
    }
}