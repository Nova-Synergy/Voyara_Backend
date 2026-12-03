using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Localization;
using Voyara.Domain.Repositories.Localization;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Persistence.Repositories.Localization;

/// <summary>EF Core implementation of <see cref="ILanguageRepository"/>.</summary>
public sealed class LanguageRepository : ILanguageRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    /// <param name="context">The database context.</param>
    public LanguageRepository(VoyaraDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<Language?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToLowerInvariant();

        return _context.Languages
            .FirstOrDefaultAsync(
                l => l.Code == normalizedCode,
                cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Language>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Languages
            .AsNoTracking()
            .OrderBy(l => l.Code)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToLowerInvariant();

        return _context.Languages
            .AnyAsync(l => l.Code == normalizedCode, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> HasTranslationsAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToLowerInvariant();

        return _context.Set<DestinationTranslation>()
            .AnyAsync(t => t.LanguageCode == normalizedCode, cancellationToken);
    }

    /// <inheritdoc />
    public void Add(Language language)
    {
        _context.Languages.Add(language);
    }

    /// <inheritdoc />
    public void Remove(Language language)
    {
        _context.Languages.Remove(language);
    }
}