using JamQuest.Application.Features.Auth.Interfaces;

namespace JamQuest.Application.Features.Auth.Commands;

public record LoginUserCommand(string Email, string Password) : IRequest<AuthResponse>;

public class LoginUserCommandHandler : IRequestHandler<LoginUserCommand, AuthResponse>
{
    // Precomputed valid BCrypt hash (work factor 12) used to equalize timing when an email is not found.
    private const string DummyPasswordHash = "$2a$12$CwTycUXWue0Thq9StjUM0uJ8z3r6kV6gJ.5wR7wI4Y5vT1a5L2q2C";

    private readonly IUserRepository _userRepository;
    private readonly IAuthService _authService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public LoginUserCommandHandler(
        IUserRepository userRepository,
        IAuthService authService,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _authService = authService;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async Task<AuthResponse> Handle(LoginUserCommand command, CancellationToken ct)
    {
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(normalizedEmail, ct);

        if (user is null)
        {
            _passwordHasher.Verify(command.Password, DummyPasswordHash);
            throw new AuthenticationException("Invalid email or password.");
        }

        // Always verify password hash before checking IsActive to prevent deactivated-account timing leaks.
        var passwordValid = _passwordHasher.Verify(command.Password, user.PasswordHash);
        if (!passwordValid || !user.IsActive)
            throw new AuthenticationException("Invalid email or password.");

        var response = await _authService.GenerateTokensAsync(user, ct);
        await _unitOfWork.CommitAsync(ct);

        return response;
    }
}
