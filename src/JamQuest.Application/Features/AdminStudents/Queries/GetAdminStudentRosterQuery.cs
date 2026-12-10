namespace JamQuest.Application.Features.AdminStudents.Queries;

public record GetAdminStudentRosterQuery(
    string? Search = null,
    string Status = StudentActivityStatus.All,
    string Sort = AdminStudentSort.LastActive,
    string Direction = AdminStudentDirection.Descending,
    int Page = 1,
    int PageSize = 25) : IRequest<PagedResult<AdminStudentRowDto>>;

public sealed class GetAdminStudentRosterQueryHandler(IAdminStudentRepository repository)
    : IRequestHandler<GetAdminStudentRosterQuery, PagedResult<AdminStudentRowDto>>
{
    public Task<PagedResult<AdminStudentRowDto>> Handle(GetAdminStudentRosterQuery query, CancellationToken ct)
    {
        var status = string.IsNullOrWhiteSpace(query.Status) ? StudentActivityStatus.All : query.Status.Trim();
        if (!StudentActivityStatus.IsValidFilter(status))
        {
            throw new BusinessRuleViolationException(
                "InvalidFilter",
                $"Status must be one of: {string.Join(", ", StudentActivityStatus.Filters)}.");
        }

        var sort = string.IsNullOrWhiteSpace(query.Sort) ? AdminStudentSort.LastActive : query.Sort.Trim();
        if (!AdminStudentSort.IsValid(sort))
        {
            throw new BusinessRuleViolationException(
                "InvalidSort",
                $"Sort must be one of: {string.Join(", ", AdminStudentSort.All)}.");
        }

        var direction = string.IsNullOrWhiteSpace(query.Direction)
            ? AdminStudentDirection.Descending
            : query.Direction.Trim();

        if (!AdminStudentDirection.IsValid(direction))
        {
            throw new BusinessRuleViolationException(
                "InvalidDirection",
                "Direction must be asc or desc.");
        }

        var filter = new AdminStudentRosterFilter(
            string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            status,
            sort,
            direction,
            Math.Max(query.Page, 1),
            Math.Clamp(query.PageSize, 1, 100));

        return repository.GetRosterAsync(filter, DateTime.UtcNow, ct);
    }
}
