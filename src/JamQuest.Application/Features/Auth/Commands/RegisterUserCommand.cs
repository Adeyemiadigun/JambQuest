using JamQuest.Application.Features.Auth.Interfaces;

namespace JamQuest.Application.Features.Auth.Commands;

public record RegisterUserCommand(string Email, string Password) : IRequest<AuthResponse>;

public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, AuthResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly IAuthService _authService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public RegisterUserCommandHandler(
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

    public async Task<AuthResponse> Handle(RegisterUserCommand command, CancellationToken ct)
    {
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var existing = await _userRepository.GetByEmailAsync(normalizedEmail, ct);
        if (existing is not null)
            throw new ConflictException("An account with this email already exists.");

        return await _unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var user = new User(normalizedEmail, _passwordHasher.Hash(command.Password));
            await _userRepository.AddAsync(user, token);
            // Flush first so PostgreSQL assigns User.Id before generating the JWT and RefreshToken FK.
            await _unitOfWork.SaveChangesAsync(token);

            var response = await _authService.GenerateTokensAsync(user, token);
            await _unitOfWork.SaveChangesAsync(token);

            return response;
        }, ct);
    }
}
