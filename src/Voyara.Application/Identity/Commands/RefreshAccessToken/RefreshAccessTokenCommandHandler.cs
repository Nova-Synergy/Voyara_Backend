using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Identity;
using Voyara.Application.DTOs;
using Voyara.Domain.Repositories.Identity;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Identity.Commands.RefreshAccessToken;

/// <summary>
/// Rotates a refresh token: the presented token is revoked and a new pair is issued. Presenting a token
/// that was already revoked is treated as theft and ends every session of the user.
/// </summary>
public sealed class RefreshAccessTokenCommandHandler
    : IRequestHandler<RefreshAccessTokenCommand, Result<AuthTokensResponse>>
{
    private static readonly Error InvalidToken =
        Error.Unauthenticated("Auth.InvalidRefreshToken", "The refresh token is invalid or has expired.");

    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly IDateTime _dateTime;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Creates the handler.</summary>
    public RefreshAccessTokenCommandHandler(
        IUserRepository userRepository,
        ITokenService tokenService,
        IDateTime dateTime,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _dateTime = dateTime;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result<AuthTokensResponse>> Handle(
        RefreshAccessTokenCommand request,
        CancellationToken cancellationToken)
    {
        var presentedHash = _tokenService.HashRefreshToken(request.RefreshToken);
        var user = await _userRepository.GetByRefreshTokenHashAsync(presentedHash, cancellationToken);
        if (user is null)
        {
            return Result.Failure<AuthTokensResponse>(InvalidToken);
        }

        var now = _dateTime.UtcNow;

        if (user.FindActiveRefreshToken(presentedHash, now) is null)
        {
            // Revoked tokens are never presented by a well-behaved client: assume theft.
            var reused = user.RefreshTokens.Any(t => t.TokenHash == presentedHash && t.RevokedAt is not null);
            if (reused)
            {
                // The user and its tokens were loaded tracked, so this revocation is written by the save below.
                // If the save fails with anything but a concurrency conflict the exception propagates: the request
                // fails closed (no tokens are issued) and nothing is reported as handled.
                user.RevokeAllRefreshTokens(now);

                try
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                }
                catch (ConcurrencyConflictException)
                {
                    // Another request already changed these tokens (revoked or rotated them); the token is invalid either way.
                }
            }

            return Result.Failure<AuthTokensResponse>(InvalidToken);
        }

        if (!user.IsActive)
        {
            return Result.Failure<AuthTokensResponse>(
                Error.Unauthenticated("Auth.AccountDeactivated", "This account is deactivated."));
        }

        user.RevokeRefreshToken(presentedHash, now);

        var newRefreshToken = _tokenService.CreateRefreshToken();
        user.IssueRefreshToken(newRefreshToken.Hash, newRefreshToken.ExpiresAt, now);

        try
        {
            // Revoking the presented token is guarded by a concurrency token: if a parallel request rotated the
            // same token first, this save fails and no second token pair is issued.
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Result.Failure<AuthTokensResponse>(InvalidToken);
        }

        var accessToken = _tokenService.CreateAccessToken(user);

        return new AuthTokensResponse(
            accessToken.Value,
            accessToken.ExpiresAt,
            newRefreshToken.Value,
            newRefreshToken.ExpiresAt);
    }
}
