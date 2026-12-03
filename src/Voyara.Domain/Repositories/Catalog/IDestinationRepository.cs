using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Enums;

namespace Voyara.Domain.Repositories.Catalog
{
    /// <summary>
    /// Persistence contract for the Destination aggregate (images, hours, exceptions, prices, translations).
    /// </summary>
    public interface IDestinationRepository
    {
        /// <summary>
        /// Gets a destination (any status) by identifier, tracked and with its translations, images, opening hours,
        /// opening exceptions and ticket prices loaded, or null when it does not exist.
        /// </summary>
        Task<Destination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Searches destinations by free text and optional status, ordered by popularity (most popular first). Used by
        /// the journey, recommendation and AI features. Results are read-only and include translations, images and
        /// ticket prices. Published destinations are only returned from an active city of an active country.
        /// </summary>
        /// <param name="searchTerm">Text matched against names and descriptions (literal, case-insensitive); null for none.</param>
        /// <param name="status">Only destinations in this status; null means any status.</param>
        /// <param name="skip">Number of results to skip.</param>
        /// <param name="take">Maximum number of results to return.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<IReadOnlyList<Destination>> SearchAsync(
            string? searchTerm,
            DestinationStatus? status,
            int skip,
            int take,
            CancellationToken cancellationToken = default);

        /// <summary>Counts the destinations <see cref="SearchAsync(string?, DestinationStatus?, int, int, CancellationToken)"/> would match.</summary>
        Task<int> CountAsync(
            string? searchTerm,
            DestinationStatus? status,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Searches destinations with the full set of public search criteria (text, status, location, category, rating,
        /// price, sorting). Results are read-only and include translations, images and ticket prices.
        /// </summary>
        Task<IReadOnlyList<Destination>> SearchAsync(
            DestinationSearchCriteria criteria,
            int skip,
            int take,
            CancellationToken cancellationToken = default);

        /// <summary>Counts the destinations matching the criteria, ignoring paging.</summary>
        Task<int> CountAsync(DestinationSearchCriteria criteria, CancellationToken cancellationToken = default);

        /// <summary>Adds a new destination to the persistence context.</summary>
        void Add(Destination destination);
    }
}
