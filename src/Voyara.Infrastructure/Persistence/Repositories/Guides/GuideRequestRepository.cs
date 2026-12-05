using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Guides;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Guides;

namespace Voyara.Infrastructure.Persistence.Repositories.Guides
{
    /// <summary>
    /// Provides persistence operations for guide requests.
    /// </summary>
    public sealed class GuideRequestRepository : IGuideRequestRepository
    {
        private readonly VoyaraDbContext _context;

        public GuideRequestRepository(VoyaraDbContext context) => _context = context;

        public void Add(GuideRequest request) => _context.Set<GuideRequest>().Add(request);

        public Task<GuideRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            _context.Set<GuideRequest>()
                .Include(r => r.ChatThreads.Where(t => !t.IsDeleted))
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);

        public Task<GuideRequest?> GetByIdWithReviewAsync(Guid id, CancellationToken cancellationToken = default) =>
            _context.Set<GuideRequest>()
                .Include(r => r.GuideReview)
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, cancellationToken);

        public Task<GuideRequest?> GetByChatThreadIdAsync(Guid chatThreadId, CancellationToken cancellationToken = default) =>
            _context.Set<GuideRequest>()
                .Include(r => r.GuideProfile)
                .Include(r => r.ChatThreads.Where(t => t.Id == chatThreadId))
                .Where(r => !r.IsDeleted && r.ChatThreads.Any(t => t.Id == chatThreadId && !t.IsDeleted))
                .FirstOrDefaultAsync(cancellationToken);

        public Task<Guid?> GetGuideProfileIdAsync(Guid requestId, CancellationToken cancellationToken = default) =>
            _context.Set<GuideRequest>()
                .AsNoTracking()
                .Where(r => r.Id == requestId && !r.IsDeleted)
                .Select(r => (Guid?)r.GuideProfileId)
                .FirstOrDefaultAsync(cancellationToken);

        public Task<bool> ExistsActiveAsync(
            Guid userId, Guid guideProfileId, DateOnly date, TimeOnly startTime, CancellationToken cancellationToken = default) =>
            _context.Set<GuideRequest>()
                .AsNoTracking()
                .AnyAsync(r => !r.IsDeleted
                    && r.UserId == userId
                    && r.GuideProfileId == guideProfileId
                    && r.Date == date
                    && r.StartTime == startTime
                    && (r.Status == RequestStatus.Pending || r.Status == RequestStatus.Accepted),
                    cancellationToken);

        public async Task<IReadOnlyList<(TimeOnly StartTime, int DurationHours)>> ListTakenSlotsAsync(
            Guid guideProfileId, DateOnly date, CancellationToken cancellationToken = default)
        {
            var slots = await _context.Set<GuideRequest>()
                .AsNoTracking()
                .Where(r => !r.IsDeleted
                    && r.GuideProfileId == guideProfileId
                    && r.Date == date
                    && (r.Status == RequestStatus.Accepted || r.Status == RequestStatus.Completed))
                .Select(r => new { r.StartTime, r.DurationHours })
                .ToListAsync(cancellationToken);

            return slots.Select(s => (s.StartTime, s.DurationHours)).ToList();
        }

        public async Task<IReadOnlyList<GuideRequest>> ListExpiredPendingAsync(
            DateTimeOffset now, int batchSize, CancellationToken cancellationToken = default) =>
            await _context.Set<GuideRequest>()
                .Where(r => !r.IsDeleted && r.Status == RequestStatus.Pending && r.ExpiresAt <= now)
                .OrderBy(r => r.ExpiresAt)
                .ThenBy(r => r.Id)
                .Take(batchSize)
                .ToListAsync(cancellationToken);

        public Task AcquireGuideLockAsync(Guid guideProfileId, CancellationToken cancellationToken = default)
        {
            // This project runs on SQL Server. The lock below uses sp_getapplock, so on any other provider fail with a
            // clear message instead of a cryptic SQL error.
            if (!_context.Database.IsSqlServer())
            {
                throw new NotSupportedException(
                    $"Per-guide locking uses SQL Server application locks and is not supported by provider '{_context.Database.ProviderName}'.");
            }

            // The lock is transaction-scoped (@LockOwner = 'Transaction'): it is released only on commit/rollback of the
            // current transaction. Outside a transaction it would be released immediately and protect nothing, so fail loudly.
            if (_context.Database.CurrentTransaction is null)
            {
                throw new InvalidOperationException(
                    "AcquireGuideLockAsync must be called inside an active transaction (use a command so TransactionBehavior opens one).");
            }

            var key = $"voyara-guide:{guideProfileId:N}";
            return _context.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC sp_getapplock @Resource = {key}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = -1",
                cancellationToken);
        }
    }
}

