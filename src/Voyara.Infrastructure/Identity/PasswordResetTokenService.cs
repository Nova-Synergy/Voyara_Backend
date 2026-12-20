using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Identity;
using Voyara.Domain.Entities.Identity;

namespace Voyara.Infrastructure.Identity;

/// <summary>
/// Stateless, HMAC-SHA256 signed password-reset tokens (the same idea as ASP.NET Core Identity's security
/// stamp tokens), so no database table is needed.
/// <para>
/// Layout of the 72 raw bytes (sent as base64url): user id (16) | expiry as Unix seconds (8) |
/// password stamp (16) | signature over the first 40 bytes (32). The stamp is derived from the user's
/// <i>current</i> password hash, so the moment the password changes every outstanding token stops
/// verifying; that makes a token single-use without storing anything.
/// </para>
/// <para>
/// The signing key is derived from <c>Jwt:SigningKey</c> with a purpose label, so a reset token can never be
/// confused with (or forged from) a JWT, and no extra secret has to be configured.
/// </para>
/// </summary>
public sealed class PasswordResetTokenService : IPasswordResetTokenService
{
    private const int GuidLength = 16;
    private const int ExpiryLength = 8;
    private const int StampLength = 16;
    private const int PayloadLength = GuidLength + ExpiryLength + StampLength;
    private const int SignatureLength = 32;
    private const int TokenLength = PayloadLength + SignatureLength;

    private static readonly byte[] KeyPurpose = Encoding.UTF8.GetBytes("voyara:password-reset:v1");

    private readonly JwtOptions _jwtOptions;
    private readonly PasswordResetOptions _options;
    private readonly IDateTime _dateTime;

    /// <summary>Creates the service.</summary>
    public PasswordResetTokenService(
        IOptions<JwtOptions> jwtOptions,
        IOptions<PasswordResetOptions> options,
        IDateTime dateTime)
    {
        _jwtOptions = jwtOptions.Value;
        _options = options.Value;
        _dateTime = dateTime;
    }

    /// <inheritdoc />
    public string Create(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var key = DeriveKey();
        var expiresAt = _dateTime.UtcNow.AddMinutes(Math.Max(1, _options.TokenLifetimeMinutes));

        var token = new byte[TokenLength];
        var payload = token.AsSpan(0, PayloadLength);

        user.Id.TryWriteBytes(payload[..GuidLength]);
        BinaryPrimitives.WriteInt64BigEndian(payload.Slice(GuidLength, ExpiryLength), expiresAt.ToUnixTimeSeconds());
        ComputeStamp(key, user).AsSpan().CopyTo(payload.Slice(GuidLength + ExpiryLength, StampLength));

        HMACSHA256.HashData(key, payload, token.AsSpan(PayloadLength, SignatureLength));

        return Base64UrlEncoder.Encode(token);
    }

    /// <inheritdoc />
    public Guid? TryGetUserId(string token)
    {
        var parsed = Parse(token);
        return parsed?.UserId;
    }

    /// <inheritdoc />
    public bool IsValidFor(string token, User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var parsed = Parse(token);
        if (parsed is null || parsed.Value.UserId != user.Id)
        {
            return false;
        }

        var expectedStamp = ComputeStamp(DeriveKey(), user);
        return CryptographicOperations.FixedTimeEquals(parsed.Value.Stamp, expectedStamp);
    }

    private (Guid UserId, byte[] Stamp)? Parse(string? token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return null;
        }

        byte[] bytes;
        try
        {
            bytes = Base64UrlEncoder.DecodeBytes(token);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            return null;
        }

        if (bytes.Length != TokenLength)
        {
            return null;
        }

        var payload = bytes.AsSpan(0, PayloadLength);
        var signature = bytes.AsSpan(PayloadLength, SignatureLength);

        var expectedSignature = HMACSHA256.HashData(DeriveKey(), payload);
        if (!CryptographicOperations.FixedTimeEquals(signature, expectedSignature))
        {
            return null;
        }

        var expiresAtUnix = BinaryPrimitives.ReadInt64BigEndian(payload.Slice(GuidLength, ExpiryLength));
        if (_dateTime.UtcNow.ToUnixTimeSeconds() >= expiresAtUnix)
        {
            return null;
        }

        var userId = new Guid(payload[..GuidLength]);
        var stamp = payload.Slice(GuidLength + ExpiryLength, StampLength).ToArray();
        return (userId, stamp);
    }

    private static byte[] ComputeStamp(byte[] key, User user)
    {
        var hash = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes("stamp:" + user.PasswordHash));
        return hash.AsSpan(0, StampLength).ToArray();
    }

    private byte[] DeriveKey()
    {
        var signingKey = Encoding.UTF8.GetBytes(_jwtOptions.SigningKey ?? string.Empty);
        if (signingKey.Length < JwtOptions.MinSigningKeyLength)
        {
            throw new InvalidOperationException(
                $"Jwt:SigningKey must be at least {JwtOptions.MinSigningKeyLength} bytes long.");
        }

        return HMACSHA256.HashData(signingKey, KeyPurpose);
    }
}
