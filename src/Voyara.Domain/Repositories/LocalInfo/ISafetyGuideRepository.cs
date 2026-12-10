using Voyara.Domain.Entities.LocalInfo;

namespace Voyara.Domain.Repositories.LocalInfo;

/// <summary>Read access to safety guides.</summary>
public interface ISafetyGuideRepository
{
    /// <summary>Lists every safety guide ordered by title.</summary>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<IReadOnlyList<SafetyGuide>> ListAsync(CancellationToken cancellationToken = default);
}
