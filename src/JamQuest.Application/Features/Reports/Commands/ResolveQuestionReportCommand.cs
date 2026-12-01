namespace JamQuest.Application.Features.Reports.Commands;

public record ResolveQuestionReportCommand(int ReportId, string Action) : IRequest;

public class ResolveQuestionReportCommandHandler(
    IQuestionReportRepository reportRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<ResolveQuestionReportCommand>
{
    public async Task Handle(ResolveQuestionReportCommand command, CancellationToken ct)
    {
        var report = await reportRepository.GetByIdAsync(command.ReportId, ct)
            ?? throw new EntityNotFoundException("QuestionReport", command.ReportId);

        switch (command.Action.Trim().ToLowerInvariant())
        {
            case "review":
            case "reviewed":
                report.MarkReviewed();
                break;
            case "dismiss":
            case "dismissed":
                report.MarkDismissed();
                break;
            case "reopen":
            case "open":
                report.Reopen();
                break;
            default:
                throw new BusinessRuleViolationException(
                    "InvalidReportAction",
                    "Action must be one of: reviewed, dismissed, reopen.");
        }

        await unitOfWork.CommitAsync(ct);
    }
}
