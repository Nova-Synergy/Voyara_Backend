using Voyara.Domain.Entities.Localization;

namespace Voyara.Domain.Repositories.Localization;

/// <summary>Persistence contract for supported languages.</summary>
public interface ILanguageRepository
{
    /// <summary>Gets a tracked language by its code (any casing).</summary>
    /// <param name="code">Language code.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The language, or <see langword="null"/> when none exists.</returns>
    Task<Language?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    /// <summary>Gets every supported language ordered by code.</summary>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<IReadOnlyList<Language>> GetAllAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Returns whether a language with the code exists (any casing).</summary>
    /// <param name="code">Language code.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    /// <summary>Returns whether any destination has a translation in the language.</summary>
    /// <param name="code">Language code.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<bool> HasTranslationsAsync(
        string code,
        CancellationToken cancellationToken = default);

    /// <summary>Starts tracking a new language so it is inserted on the next save.</summary>
    /// <param name="language">The language to add.</param>
    void Add(Language language);

    /// <summary>Marks a language for deletion on the next save.</summary>
    /// <param name="language">The language to remove.</param>
    void Remove(Language language);
}
