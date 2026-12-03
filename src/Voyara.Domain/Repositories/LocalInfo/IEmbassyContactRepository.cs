using Voyara.Domain.Entities.LocalInfo;

namespace Voyara.Domain.Repositories.LocalInfo;

/// <summary>Read access to embassy contacts.</summary>
public interface IEmbassyContactRepository
{
    /// <summary>Lists embassy contacts ordered by host country and name.</summary>
    /// <param name="hostCountryCodes">Host countries (ISO 3166-1 alpha-2) to keep; empty keeps every host country.</param>
    /// <param name="nationalityCode">Represented nationality to keep; null or blank keeps every nationality.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<IReadOnlyList<EmbassyContact>> ListAsync(
        IReadOnlyCollection<string> hostCountryCodes,
        string? nationalityCode,
        CancellationToken cancellationToken = default);
}
