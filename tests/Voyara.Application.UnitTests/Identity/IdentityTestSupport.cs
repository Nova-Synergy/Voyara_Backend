using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Identity;
using Voyara.Domain.Entities.Identity;
using Voyara.Domain.Repositories.Identity;

namespace Voyara.Application.UnitTests.Identity;

/// <summary>Controllable clock.</summary>
internal sealed class FakeClock : IDateTime
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
}

/// <summary>
/// Unit of work whose saves can be made to fail, emulating database errors
/// (unique violations, optimistic-concurrency conflicts, outages).
/// </summary>
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    private int _saveCalls;

    /// <summary>Receives the 1-based number of the save call; returns the exception to throw, or null to succeed.</summary>
    public Func<int, Exception?>? FailOnSave { get; set; }

    public int SaveCalls => _saveCalls;

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var call = Interlocked.Increment(ref _saveCalls);
        var failure = FailOnSave?.Invoke(call);
        if (failure is not null)
        {
            throw failure;
        }

        return Task.FromResult(1);
    }

    public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}

internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    /// <summary>When set, every refresh-token lookup returns a new independent instance (emulates parallel requests).</summary>
    public Func<User>? LoadFactory { get; set; }

    /// <summary>When true, ExistsByEmailAsync always answers false (emulates the check-then-insert race window).</summary>
    public bool ExistsAlwaysFalse { get; set; }

    public List<(User User, string PasswordHash)> PasswordHashUpdates { get; } = [];

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Users.FirstOrDefault(u => u.Id == id));

    public Task<User?> GetByIdWithRefreshTokensAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Users.FirstOrDefault(u => u.Id == id));
        => GetByIdAsync(id, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return Task.FromResult(Users.FirstOrDefault(u => u.Email == normalized));
    }

    public Task<User?> GetByRefreshTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        if (LoadFactory is not null)
        {
            return Task.FromResult<User?>(LoadFactory());
        }

        return Task.FromResult(Users.FirstOrDefault(u => u.RefreshTokens.Any(t => t.TokenHash == tokenHash)));
    }

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return Task.FromResult(!ExistsAlwaysFalse && Users.Any(u => u.Email == normalized));
    }

    public void UpdatePasswordHash(User user, string passwordHash) => PasswordHashUpdates.Add((user, passwordHash));

    public void Add(User user) => Users.Add(user);
}

internal sealed class FakeRoleRepository : IRoleRepository
{
    public List<Role> Roles { get; } = [];

    public Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
        => Task.FromResult(Roles.FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)));
}

/// <summary>Deterministic hasher: "hash:{password}" is current, "old:{password}" is valid but outdated.</summary>
internal sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => "hash:" + password;

    public PasswordVerificationOutcome Verify(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(passwordHash))
        {
            return PasswordVerificationOutcome.Failed;
        }

        if (passwordHash == "hash:" + password)
        {
            return PasswordVerificationOutcome.Success;
        }

        return passwordHash == "old:" + password
            ? PasswordVerificationOutcome.SuccessRehashNeeded
            : PasswordVerificationOutcome.Failed;
    }
}

internal sealed class FakeTokenService : ITokenService
{
    private readonly FakeClock _clock;
    private int _counter;

    public FakeTokenService(FakeClock clock) => _clock = clock;

    public AccessToken CreateAccessToken(User user)
        => new($"access-{user.Email}", _clock.UtcNow.AddMinutes(60));

    public GeneratedRefreshToken CreateRefreshToken()
    {
        var raw = $"refresh-{Interlocked.Increment(ref _counter)}";
        return new GeneratedRefreshToken(raw, HashRefreshToken(raw), _clock.UtcNow.AddDays(14));
    }

    public string HashRefreshToken(string rawToken) => "rt:" + rawToken;
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }

    public string? Email { get; set; }

    public bool IsAuthenticated => UserId is not null;

    public bool IsInRole(string role) => false;
}

internal static class IdentityTestData
{
    public const string Email = "tourist@example.com";
    public const string Password = "Passw0rd!";
    public const string SeedRefreshToken = "seed-refresh-token";

    /// <summary>Creates an active user with a "hash:" password hash and the given roles.</summary>
    public static User CreateUser(
        string email = Email,
        string? passwordHash = null,
        params string[] roles)
    {
        var user = User.Create("Test User", email, passwordHash ?? "hash:" + Password);
        foreach (var role in roles)
        {
            user.AssignRole(Role.Create(role));
        }

        return user;
    }

    /// <summary>Creates an active user that already holds one active refresh token (raw value <see cref="SeedRefreshToken"/>).</summary>
    public static User CreateUserWithRefreshToken(FakeClock clock, string rawToken = SeedRefreshToken)
    {
        var user = CreateUser(roles: ["Tourist"]);
        user.IssueRefreshToken("rt:" + rawToken, clock.UtcNow.AddDays(14), clock.UtcNow);
        return user;
    }
}
