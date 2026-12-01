namespace JamQuest.Application.Features.Auth.Commands;

public record ChangePasswordCommand(int UserId, string CurrentPassword, string NewPassword) : IRequest;

public class ChangePasswordCommandHandler(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork) : IRequestHandler<ChangePasswordCommand>
{
    public async Task Handle(ChangePasswordCommand command, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(command.UserId, ct)
            ?? throw new EntityNotFoundException("User", command.UserId);

        if (!passwordHasher.Verify(command.CurrentPassword, user.PasswordHash))
            throw new AuthenticationException("Current password is incorrect.");

        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            user.UpdatePassword(passwordHasher.Hash(command.NewPassword));
            await unitOfWork.SaveChangesAsync(token);
            await refreshTokenRepository.RevokeAllActiveForUserAsync(user.Id, token);
        }, ct);
    }
}

public record LogoutAllCommand(int UserId) : IRequest;

public class LogoutAllCommandHandler(IRefreshTokenRepository refreshTokenRepository)
    : IRequestHandler<LogoutAllCommand>
{
    public Task Handle(LogoutAllCommand command, CancellationToken ct) =>
        refreshTokenRepository.RevokeAllActiveForUserAsync(command.UserId, ct);
}
