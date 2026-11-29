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
        var existing = await _userRepository.GetByEmailAsync(command.Email, ct);
        if (existing is not null)
            throw new BusinessRuleViolationException("EmailAlreadyRegistered", $"The email {command.Email} is already registered.");

        var user = new User(command.Email, _passwordHasher.Hash(command.Password));
        await _userRepository.AddAsync(user, ct);

        var response = await _authService.GenerateTokensAsync(user, ct);
        await _unitOfWork.CommitAsync(ct);

        return response;
    }
}
