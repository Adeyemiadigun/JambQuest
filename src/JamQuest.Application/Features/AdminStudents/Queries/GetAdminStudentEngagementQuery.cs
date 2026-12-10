namespace JamQuest.Application.Features.AdminStudents.Queries;

public record GetAdminStudentEngagementQuery(int Days = 30) : IRequest<AdminStudentEngagementDto>;

public sealed class GetAdminStudentEngagementQueryHandler(IAdminStudentRepository repository)
    : IRequestHandler<GetAdminStudentEngagementQuery, AdminStudentEngagementDto>
{
    /// <summary>
    /// Lower bound keeps the daily series readable; upper bound stops one request from
    /// loading a year of attempt rows into the zero-fill loop.
    /// </summary>
    public const int MinimumDays = 7;
    public const int MaximumDays = 90;

    public Task<AdminStudentEngagementDto> Handle(GetAdminStudentEngagementQuery query, CancellationToken ct)
    {
        if (query.Days is < MinimumDays or > MaximumDays)
        {
            throw new BusinessRuleViolationException(
                "InvalidFilter",
                $"Days must be between {MinimumDays} and {MaximumDays}.");
        }

        return repository.GetEngagementAsync(query.Days, DateTime.UtcNow, ct);
    }
}
