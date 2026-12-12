
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Voyara.Application.Administration.Users;
using Voyara.Application.DTOs;
using Voyara.Application.DTOs.Users;
using Voyara.Domain.Entities.Identity;
using Voyara.Domain.Enums;

namespace Voyara.Infrastructure.Persistence.Repositories.Identity
{
    /// <summary>
    /// EF Core read side of admin user management;
    /// projects straight to DTOs and never loads secrets.
    /// </summary>
    public sealed class AdminUserReadRepository : IAdminUserReadRepository
    {
        private readonly VoyaraDbContext _context;

        public AdminUserReadRepository(VoyaraDbContext context)
            => _context = context;

        public async Task<PagedResult<AdminUserListItemDto>> SearchAsync(
            AdminUserSearchCriteria criteria,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var query = _context.Set<User>().AsNoTracking();

            if (criteria.Search is { } search &&
                !string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                var pattern = $"%{term}%";

                query = query.Where(u =>
                    EF.Functions.Like(u.FullName, pattern) ||
                    EF.Functions.Like(u.Email, pattern));
            }

            if (criteria.Role is { } role)
            {
                query = query.Where(u =>
                    u.Roles.Any(r => r.Name == role));
            }

            if (criteria.IsActive is { } isActive)
            {
                query = query.Where(u =>
                    u.IsActive == isActive);
            }

            if (criteria.Nationality is { } nationality)
            {
                query = query.Where(u =>
                    u.TouristProfile != null &&
                    u.TouristProfile.NationalityCode == nationality);
            }

            if (criteria.CreatedFrom is { } createdFrom)
            {
                query = query.Where(u =>
                    u.CreatedAt >= createdFrom);
            }

            if (criteria.CreatedTo is { } createdTo)
            {
                query = query.Where(u =>
                    u.CreatedAt <= createdTo);
            }

            var total = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderBy(u => u.CreatedAt)
                .ThenBy(u => u.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new AdminUserListItemDto(
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.IsActive,
                    u.EmailConfirmed,
                    u.Roles.Select(r => r.Name).ToList(),
                    u.CreatedAt,
                    u.TouristProfile != null
                        ? u.TouristProfile.NationalityCode
                        : null))
                .ToListAsync(cancellationToken);

            return new PagedResult<AdminUserListItemDto>(
                items,
                total,
                page,
                pageSize);
        }

        public Task<AdminUserDetailsDto?> GetDetailsAsync(
            Guid userId,
            CancellationToken cancellationToken = default) =>
            _context.Set<User>()
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new AdminUserDetailsDto(
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.IsActive,
                    u.EmailConfirmed,
                    u.Roles.Select(r => r.Name).ToList(),
                    u.CreatedAt,
                    u.TouristProfile != null
                        ? u.TouristProfile.NationalityCode
                        : null,
                    u.TouristProfile != null
                        ? u.TouristProfile.PreferredLanguage
                        : null,
                    u.TouristProfile != null
                        ? (BudgetLevel?)u.TouristProfile.Budget
                        : null,
                    u.TouristProfile != null
                        ? u.TouristProfile.PhotoUrl
                        : null))
                .FirstOrDefaultAsync(cancellationToken);
    }
}
