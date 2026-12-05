using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Enums;

namespace Voyara.Domain.Repositories.Catalog
{
    /// <summary>
    /// Persistence contract for the Destination aggregate (images, hours, exceptions, prices, translations).
    /// </summary>
    public interface IDestinationRepository
    {
        /// <summary>Gets a tracked destination with its whole aggregate loaded.</summary>
        /// <param name="id">Identifier of the destination.</param>
        /// <param name="cancellationToken">Token that cancels the operation.</param>
        /// <returns>The destination, or <see langword="null"/> when none exists.</returns>
        Task<Destination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a read-only page of destinations, most popular first. The search term is matched against the
        /// translated names and descriptions in every language.
        /// </summary>
        /// <param name="searchTerm">Text to look for; <see langword="null"/> or blank matches everything.</param>
        /// <param name="status">Lifecycle status to keep; <see langword="null"/> keeps every status.</param>
        /// <param name="skip">Number of destinations to skip.</param>
        /// <param name="take">Maximum number of destinations to return.</param>
        /// <param name="cancellationToken">Token that cancels the operation.</param>
        Task<IReadOnlyList<Destination>> SearchAsync(
            string? searchTerm,
            DestinationStatus? status,
            int skip,
            int take,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a read-only page of destinations that match the public catalog search criteria
        /// (text, status, location, category, rating, price) in the requested order.
        /// </summary>
        /// <param name="criteria">Filters and ordering.</param>
        /// <param name="skip">Number of destinations to skip.</param>
        /// <param name="take">Maximum number of destinations to return.</param>
        /// <param name="cancellationToken">Token that cancels the operation.</param>
        Task<IReadOnlyList<Destination>> SearchAsync(
            Repositories.Catalog.DestinationSearchCriteria criteria,
            int skip,
            int take,
            CancellationToken cancellationToken = default);

        /// <summary>Counts the destinations matched by the same criteria as the criteria-based search.</summary>
        /// <param name="criteria">Filters.</param>
        /// <param name="cancellationToken">Token that cancels the operation.</param>
        Task<int> CountAsync(
            Repositories.Catalog.DestinationSearchCriteria criteria,
            CancellationToken cancellationToken = default);

        /// <summary>Counts the destinations matched by the same filters as <see cref="SearchAsync"/>.</summary>
        /// <param name="searchTerm">Text to look for; <see langword="null"/> or blank matches everything.</param>
        /// <param name="status">Lifecycle status to keep; <see langword="null"/> keeps every status.</param>
        /// <param name="cancellationToken">Token that cancels the operation.</param>
        Task<int> CountAsync(
            string? searchTerm,
            DestinationStatus? status,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets read-only destinations with their whole aggregate and their city and country loaded.
        /// Unknown identifiers are skipped; the order of the result is not defined.
        /// </summary>
        /// <param name="ids">Identifiers of the destinations.</param>
        /// <param name="cancellationToken">Token that cancels the operation.</param>
        Task<IReadOnlyList<Destination>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default);

        /// <summary>Starts tracking a new destination so it is inserted on the next save.</summary>
        /// <param name="destination">The destination to add.</param>
        void Add(Destination destination);
    }
}
