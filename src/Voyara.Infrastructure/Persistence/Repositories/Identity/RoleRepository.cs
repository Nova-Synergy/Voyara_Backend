
using Microsoft.EntityFrameworkCore;

using Voyara.Domain.Entities.Identity;
using Voyara.Domain.Repositories.Identity;

namespace Voyara.Infrastructure.Persistence.Repositories.Identity
{
    /// <summary>
    /// EF Core implementation of <see cref="IRoleRepository"/>.
    /// </summary>
    public sealed class RoleRepository : IRoleRepository
    {
        private readonly VoyaraDbContext _context;

        /// <summary>
        /// Creates the repository.
        /// </summary>
        public RoleRepository(VoyaraDbContext context)
            => _context = context;

        /// <inheritdoc />
        public Task<Role?> GetByNameAsync(
            string name,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            var normalized = name.Trim();

            return _context.Roles
                .FirstOrDefaultAsync(
                    r => EF.Functions.Collate(
                        r.Name,
                        "SQL_Latin1_General_CP1_CI_AS") == normalized,
                    cancellationToken);
        }
    }
}
