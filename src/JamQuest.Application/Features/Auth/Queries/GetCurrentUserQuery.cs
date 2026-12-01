namespace JamQuest.Application.Features.Auth.Queries;

public record GetCurrentUserQuery(int UserId) : IRequest<UserProfileDto>;

public class GetCurrentUserQueryHandler(IUserRepository userRepository)
    : IRequestHandler<GetCurrentUserQuery, UserProfileDto>
{
    public async Task<UserProfileDto> Handle(GetCurrentUserQuery query, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(query.UserId, ct)
            ?? throw new EntityNotFoundException("User", query.UserId);

        return new UserProfileDto(user.Id, user.Email, user.Role, user.IsActive, user.CreatedAt);
    }
}
