using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Auth.Interfaces;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace JamQuest.Infrastructure.Services;

public class JwtService : IAuthService
{
    private readonly IConfiguration _config;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;

    public JwtService(
        IConfiguration config,
        IRefreshTokenRepository refreshTokens,
        IUserRepository users,
        IUnitOfWork unitOfWork)
    {
        _config = config;
        _refreshTokens = refreshTokens;
        _users = users;
        _unitOfWork = unitOfWork;
    }

    public Task<AuthResponse> GenerateTokensAsync(User user, CancellationToken ct = default) =>
        StageTokensAsync(user, ct);

    public async Task<AuthResponse> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        var tokenHash = HashToken(refreshToken);
        var storedToken = await _refreshTokens.GetByTokenHashAsync(tokenHash, ct);

        if (storedToken is null || !storedToken.IsActive)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var user = await _users.GetByIdAsync(storedToken.UserId, ct);
        if (user is null || !user.IsActive)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var response = await StageTokensAsync(user, ct);

        // Rotate: the presented token is no longer usable after a successful refresh.
        storedToken.Revoke(HashToken(response.RefreshToken));
        await _unitOfWork.CommitAsync(ct);

        return response;
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        var storedToken = await _refreshTokens.GetByTokenHashAsync(HashToken(refreshToken), ct);
        if (storedToken is null) return;

        storedToken.Revoke();
        await _unitOfWork.CommitAsync(ct);
    }

    private async Task<AuthResponse> StageTokensAsync(User user, CancellationToken ct)
    {
        var (accessToken, accessTokenExpiresAt) = CreateAccessToken(user);

        var refreshToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(48));
        var refreshTokenExpiresAt = DateTime.UtcNow.AddDays(
            _config.GetValue("Jwt:RefreshTokenExpiryDays", 7));

        var storedToken = new RefreshToken(user.Id, HashToken(refreshToken), refreshTokenExpiresAt);
        await _refreshTokens.AddAsync(storedToken, ct);

        return new AuthResponse(accessToken, refreshToken, user.Email, user.Id, accessTokenExpiresAt);
    }

    private (string Token, DateTime ExpiresAt) CreateAccessToken(User user)
    {
        var keyValue = _config["Jwt:Key"] ?? "dev-secret-key-change-me-in-production";
        if (Encoding.UTF8.GetByteCount(keyValue) < 32)
            throw new InvalidOperationException("Jwt:Key must be at least 32 bytes.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyValue));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var expiresAt = DateTime.UtcNow.AddMinutes(_config.GetValue("Jwt:AccessTokenExpiryMinutes", 15));
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "jamquest",
            audience: _config["Jwt:Audience"] ?? "jamquest-app",
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
