using Voyara.Domain.Entities.Catalog;

namespace Voyara.Domain.Repositories.Catalog;

/// <summary>
/// Persistence contract for the Destination aggregate.
/// </summary>
public interface IDestinationRepository
{
    /// <summary>
    /// Gets a tracked destination with its aggregate, city, and country loaded.
    /// </summary>
    public interface IDestinationRepository
    {
        /// <summary>Gets a destination by identifier.</summary>
        Task<Destination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>Gets destinations by a set of identifiers.</summary>
        Task<IReadOnlyList<Destination>> GetByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default);

        /// <summary>Returns destinations matching an optional search term and status.</summary>
        Task<IReadOnlyList<Destination>> SearchAsync(
            string? searchTerm,
            DestinationStatus? status,
            int skip,
            int take,
            CancellationToken cancellationToken = default);

        /// <summary>Returns destinations matching structured search criteria.</summary>
        Task<IReadOnlyList<Destination>> SearchAsync(
            DestinationSearchCriteria criteria,
            int skip,
            int take,
            CancellationToken cancellationToken = default);

        /// <summary>Registers a new destination for insertion.</summary>
        void Add(Destination destination);

        /// <summary>Counts destinations matching an optional search term and status.</summary>
        Task<int> CountAsync(string? searchTerm, DestinationStatus? status, CancellationToken cancellationToken = default);

        /// <summary>Counts destinations matching structured search criteria.</summary>
        Task<int> CountAsync(DestinationSearchCriteria criteria, CancellationToken cancellationToken = default);
    }
}
