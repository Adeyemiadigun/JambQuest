namespace JamQuest.Application.Features.Reports.Commands;

public record ReportQuestionCommand(int UserId, int QuestionId, string Reason, string? Description) : IRequest;

public class ReportQuestionCommandHandler : IRequestHandler<ReportQuestionCommand>
{
    private readonly IQuestionReportRepository _reportRepository;
    private readonly IQuestionRepository _questionRepository;

    public ReportQuestionCommandHandler(IQuestionReportRepository reportRepository, IQuestionRepository questionRepository)
    {
        _reportRepository = reportRepository;
        _questionRepository = questionRepository;
    }

    public async Task Handle(ReportQuestionCommand command, CancellationToken ct)
    {
        var question = await _questionRepository.GetByIdAsync(command.QuestionId, ct);
        if (question is null) throw new EntityNotFoundException("Question", command.QuestionId);

        var report = new QuestionReport(command.QuestionId, command.UserId, command.Reason, command.Description);
        await _reportRepository.AddAsync(report, ct);
        await _reportRepository.SaveChangesAsync(ct);
    }
}
