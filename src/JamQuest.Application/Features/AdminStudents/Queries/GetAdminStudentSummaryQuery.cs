namespace JamQuest.Application.Features.AdminStudents.Queries;

public record GetAdminStudentSummaryQuery(
    int UserId,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null) : IRequest<AdminStudentSummaryDto>;

public sealed class GetAdminStudentSummaryQueryHandler(IAdminStudentRepository repository)
    : IRequestHandler<GetAdminStudentSummaryQuery, AdminStudentSummaryDto>
{
    public async Task<AdminStudentSummaryDto> Handle(GetAdminStudentSummaryQuery query, CancellationToken ct)
    {
        var (fromUtc, toUtc) = ResolveTimeFrame(query.FromUtc, query.ToUtc);

        if (fromUtc > toUtc)
            throw new BusinessRuleViolationException("InvalidFilter", "FromUtc must be on or before ToUtc.");

        return await repository.GetSummaryAsync(query.UserId, fromUtc, toUtc, ct)
            ?? throw new EntityNotFoundException("User", query.UserId);
    }

    private static (DateTime FromUtc, DateTime ToUtc) ResolveTimeFrame(DateTime? from, DateTime? to)
    {
        var toUtc = to ?? DateTime.UtcNow.Date;
        var fromUtc = from ?? toUtc.AddDays(-30);
        return (fromUtc, toUtc);
    }
}
