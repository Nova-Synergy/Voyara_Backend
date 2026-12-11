using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Voyara.Application.Administration.Users;
using Voyara.Domain.Entities.Identity;

namespace Voyara.Infrastructure.Persistence.Repositories.Identity
{

    /// <summary>
    /// EF Core write side of admin user management. It works on the scoped <see cref="VoyaraDbContext"/>, the same
    /// context the handler's unit of work saves, and never saves itself.
    /// </summary>
    public sealed class AdminUserStore : IAdminUserStore
    {
        private readonly VoyaraDbContext _context;

        public AdminUserStore(VoyaraDbContext context) => _context = context;

        public Task<User?> GetUserForUpdateAsync(Guid userId, CancellationToken cancellationToken = default) =>
            _context.Set<User>()
                .Include(u => u.Roles)
                .Include(u => u.RefreshTokens)
                .AsSingleQuery()
                .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        public Task<Role?> FindRoleByNameAsync(string roleName, CancellationToken cancellationToken = default) =>
            _context.Set<Role>().FirstOrDefaultAsync(r => r.Name == roleName, cancellationToken);

        public Task<bool> AnyOtherActiveUserInRoleAsync(
            string roleName, Guid excludedUserId, CancellationToken cancellationToken = default) =>
            _context.Set<User>()
                .AsNoTracking()
                .AnyAsync(
                    u => u.Id != excludedUserId && u.IsActive && u.Roles.Any(r => r.Name == roleName),
                    cancellationToken);
    }
}
