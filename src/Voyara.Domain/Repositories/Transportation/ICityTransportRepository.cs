using Voyara.Domain.Entities.Transportation;

namespace Voyara.Domain.Repositories.Transportation;

/// <summary>Persistence contract for the CityTransport aggregate.</summary>
public interface ICityTransportRepository
{
    /// <summary>Gets a city transport with its routes, stations and linked destinations, or <see langword="null"/>.</summary>
    Task<CityTransport?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Lists read-only city transports (with routes and stations) that are linked to any of the destinations.</summary>
    /// <param name="destinationIds">Identifiers of the destinations.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<IReadOnlyList<CityTransport>> ListByDestinationIdsAsync(
        IReadOnlyCollection<Guid> destinationIds,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a city transport already exists for the city and transport type.</summary>
    Task<bool> ExistsAsync(Guid cityId, int transportTypeId, CancellationToken cancellationToken = default);

    /// <summary>Registers a new city transport for insertion.</summary>
    void Add(CityTransport cityTransport);

    /// <summary>Registers a city transport for removal (turned into a soft delete on save).</summary>
    void Remove(CityTransport cityTransport);
}
