namespace JamQuest.Application.Features.Auth.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> GenerateTokensAsync(User user, CancellationToken ct = default);
    Task<AuthResponse> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct = default);
    Task RevokeRefreshTokenAsync(int userId, string refreshToken, CancellationToken ct = default);
}
