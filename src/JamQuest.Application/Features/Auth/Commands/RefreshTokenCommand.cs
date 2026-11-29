using JamQuest.Application.Features.Auth.Interfaces;

namespace JamQuest.Application.Features.Auth.Commands;

public record RefreshTokenCommand(string RefreshToken) : IRequest<AuthResponse>;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, AuthResponse>
{
    private readonly IAuthService _authService;

    public RefreshTokenCommandHandler(IAuthService authService) => _authService = authService;

    public Task<AuthResponse> Handle(RefreshTokenCommand command, CancellationToken ct) =>
        _authService.RefreshAccessTokenAsync(command.RefreshToken, ct);
}

public record RevokeRefreshTokenCommand(int UserId, string RefreshToken) : IRequest;

public class RevokeRefreshTokenCommandHandler : IRequestHandler<RevokeRefreshTokenCommand>
{
    private readonly IAuthService _authService;

    public RevokeRefreshTokenCommandHandler(IAuthService authService) => _authService = authService;

    public async Task Handle(RevokeRefreshTokenCommand command, CancellationToken ct) =>
        await _authService.RevokeRefreshTokenAsync(command.UserId, command.RefreshToken, ct);
}
