using JamQuest.Application.Features.AdminStudents.Queries;

namespace JamQuest.Application.Features.AdminStudents.Validators;

public sealed class GetAdminStudentRosterQueryValidator : AbstractValidator<GetAdminStudentRosterQuery>
{
    public GetAdminStudentRosterQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);

        RuleFor(x => x.Status)
            .Must(StudentActivityStatus.IsValidFilter)
            .WithMessage($"Status must be one of: {string.Join(", ", StudentActivityStatus.Filters)}.");

        RuleFor(x => x.Sort)
            .Must(AdminStudentSort.IsValid)
            .WithMessage($"Sort must be one of: {string.Join(", ", AdminStudentSort.All)}.");

        RuleFor(x => x.Direction)
            .Must(AdminStudentDirection.IsValid)
            .WithMessage("Direction must be asc or desc.");

        RuleFor(x => x.Search)
            .MaximumLength(255)
            .When(x => x.Search is not null);
    }
}

public sealed class GetAdminStudentSummaryQueryValidator : AbstractValidator<GetAdminStudentSummaryQuery>
{
    public GetAdminStudentSummaryQueryValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);

        RuleFor(x => x.FromUtc)
            .LessThanOrEqualTo(x => x.ToUtc)
            .When(x => x.FromUtc.HasValue && x.ToUtc.HasValue)
            .WithMessage("FromUtc must be on or before ToUtc.");
    }
}

public sealed class GetAdminStudentEngagementQueryValidator : AbstractValidator<GetAdminStudentEngagementQuery>
{
    public GetAdminStudentEngagementQueryValidator()
    {
        RuleFor(x => x.Days)
            .InclusiveBetween(
                GetAdminStudentEngagementQueryHandler.MinimumDays,
                GetAdminStudentEngagementQueryHandler.MaximumDays);
    }
}
