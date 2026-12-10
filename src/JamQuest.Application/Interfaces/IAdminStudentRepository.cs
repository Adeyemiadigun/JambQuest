namespace JamQuest.Application.Interfaces;

/// <summary>
/// Read-only cross-aggregate projections for the admin student roster. Deliberately not a
/// generic repository: the roster, the per-student drill-down and the cohort summary are
/// the only three shapes the admin surface needs, and each is a purpose-built query.
/// </summary>
public interface IAdminStudentRepository
{
    Task<PagedResult<AdminStudentRowDto>> GetRosterAsync(
        AdminStudentRosterFilter filter,
        DateTime utcNow,
        CancellationToken ct = default);

    Task<AdminStudentSummaryDto?> GetSummaryAsync(
        int userId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct = default);

    Task<AdminStudentEngagementDto> GetEngagementAsync(
        int days,
        DateTime utcNow,
        CancellationToken ct = default);
}
