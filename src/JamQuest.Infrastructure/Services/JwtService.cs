using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Auth.Interfaces;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using JamQuest.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace JamQuest.Infrastructure.Services;

public class JwtService : IAuthService
{
    private readonly JwtOptions _options;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<JwtService> _logger;

    public JwtService(
        IOptions<JwtOptions> options,
        IRefreshTokenRepository refreshTokens,
        IUserRepository users,
        IUnitOfWork unitOfWork,
        ILogger<JwtService> logger)
    {
        _options = options.Value;
        _refreshTokens = refreshTokens;
        _users = users;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public Task<AuthResponse> GenerateTokensAsync(User user, CancellationToken ct = default) =>
        StageTokensAsync(user, ct);

    public async Task<AuthResponse> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var tokenHash = HashToken(refreshToken);
        var storedToken = await _refreshTokens.GetByTokenHashAsync(tokenHash, ct);

        if (storedToken is null)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        if (storedToken.IsRevoked)
        {
            // Token replay detected: revoke all active sessions for this user.
            _logger.LogWarning(
                "Security alert: revoked refresh token reuse detected for UserId {UserId}. Revoking all active refresh tokens.",
                storedToken.UserId);

            await _refreshTokens.RevokeAllActiveForUserAsync(storedToken.UserId, ct);
            await _unitOfWork.CommitAsync(ct);
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");
        }

        if (!storedToken.IsActive)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var user = await _users.GetByIdAsync(storedToken.UserId, ct);
        if (user is null || !user.IsActive)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var response = await StageTokensAsync(user, ct);

        // Rotate atomically within the unit of work commit (guarded by xmin concurrency token on RefreshToken).
        storedToken.Revoke(HashToken(response.RefreshToken));
        await _unitOfWork.CommitAsync(ct);

        return response;
    }

    public async Task RevokeRefreshTokenAsync(int userId, string refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;

        var storedToken = await _refreshTokens.GetByTokenHashAsync(HashToken(refreshToken), ct);
        if (storedToken is null) return;

        if (storedToken.UserId != userId)
            throw new ForbiddenException("You do not own this refresh token.");

        storedToken.Revoke();
        await _unitOfWork.CommitAsync(ct);
    }

    private async Task<AuthResponse> StageTokensAsync(User user, CancellationToken ct)
    {
        var (accessToken, accessTokenExpiresAt) = CreateAccessToken(user);

        var refreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(48));
        var refreshTokenExpiresAt = DateTime.UtcNow.AddDays(_options.RefreshTokenExpiryDays);

        var storedToken = new RefreshToken(user.Id, HashToken(refreshToken), refreshTokenExpiresAt);
        await _refreshTokens.AddAsync(storedToken, ct);

        return new AuthResponse(accessToken, refreshToken, user.Email, user.Id, accessTokenExpiresAt);
    }

    private (string Token, DateTime ExpiresAt) CreateAccessToken(User user)
    {
        if (string.IsNullOrWhiteSpace(_options.Key) || Encoding.UTF8.GetByteCount(_options.Key) < 32)
            throw new InvalidOperationException("Jwt:Key must be at least 32 bytes.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var expiresAt = DateTime.UtcNow.AddMinutes(_options.AccessTokenExpiryMinutes);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
