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
    /// <param name="id">Identifier of the destination.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The destination, or null when none exists.</returns>
    Task<Destination?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a read-only page of destinations matching the supplied search criteria.
    /// </summary>
    /// <param name="criteria">Filters and sorting options.</param>
    /// <param name="skip">Number of matching destinations to skip.</param>
    /// <param name="take">Maximum number of destinations to return.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<IReadOnlyList<Destination>> SearchAsync(
        DestinationSearchCriteria criteria,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts destinations matching the supplied search criteria.
    /// </summary>
    /// <param name="criteria">Filters to apply.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<int> CountAsync(
        DestinationSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets read-only destinations with their aggregate, city, and country loaded.
    /// Unknown identifiers are skipped; result order is not defined.
    /// </summary>
    /// <param name="ids">Destination identifiers.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<IReadOnlyList<Destination>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts tracking a new destination so it is inserted on the next save.
    /// </summary>
    /// <param name="destination">The destination to add.</param>
    void Add(Destination destination);
}