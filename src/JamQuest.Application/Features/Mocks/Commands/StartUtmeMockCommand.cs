using JamQuest.Application.Interfaces;

namespace JamQuest.Application.Features.Mocks.Commands;

public record StartUtmeMockCommand(
    int UserId,
    List<int> SubjectIds,
    int? TargetCutoff,
    int TimeLimitMinutes,
    int? Seed) : IRequest<StartUtmeMockResponse>;

public sealed class StartUtmeMockCommandHandler(
    ISubjectRepository subjectRepository,
    IUtmeMockRepository mockRepository,
    IAttemptRepository attemptRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<StartUtmeMockCommand, StartUtmeMockResponse>
{
    public async Task<StartUtmeMockResponse> Handle(StartUtmeMockCommand command, CancellationToken ct)
    {
        if (command.SubjectIds is null || command.SubjectIds.Count != 4 || command.SubjectIds.Distinct().Count() != 4)
            throw new BusinessRuleViolationException("InvalidMockSubjectSet", "A UTME mock requires exactly four distinct subjects.");
        if (command.TargetCutoff is < 0 or > 400)
            throw new BusinessRuleViolationException("InvalidTargetCutoff", "Target cutoff must be between 0 and 400.");
        if (command.TimeLimitMinutes is < 60 or > 180)
            throw new BusinessRuleViolationException("InvalidMockTimeLimit", "Mock time limit must be between 60 and 180 minutes.");

        var subjects = await subjectRepository.GetByIdsAsync(command.SubjectIds, ct);
        if (subjects.Count != 4)
            throw new BusinessRuleViolationException("InvalidMockSubjectSet", "One or more selected subjects are inactive or missing.");

        var english = subjects.Where(s => s.Code.Equals("ENG", StringComparison.OrdinalIgnoreCase)
            || s.Name.Contains("English", StringComparison.OrdinalIgnoreCase)).ToList();
        if (english.Count != 1)
            throw new BusinessRuleViolationException("InvalidMockSubjectSet", "Exactly one English subject is required.");

        var science = subjects.Where(s => s.Id != english[0].Id).ToList();
        var scienceCodes = science.Select(s => s.Code.ToUpperInvariant()).ToHashSet();
        if (science.Count != 3 || !scienceCodes.SetEquals(["PHY", "CHM", "BIO"]))
            throw new BusinessRuleViolationException("InvalidMockSubjectSet", "Select English plus Physics, Chemistry, and Biology.");

        List<Question> questions;
        try
        {
            questions = await mockRepository.SelectWeightedMockQuestionsAsync(command.SubjectIds, command.Seed, ct);
        }
        catch (InvalidOperationException ex)
        {
            throw new BusinessRuleViolationException("MockInsufficientQuestions", ex.Message);
        }

        if (questions.Count != UtmeMockScoring.TotalQuestions)
            throw new BusinessRuleViolationException("MockInsufficientQuestions", "The mock requires exactly 180 questions.");

        var attempt = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var newAttempt = Attempt.CreateUtmeMock(command.UserId, UtmeMockScoring.TotalQuestions, command.TimeLimitMinutes);
            await attemptRepository.AddAsync(newAttempt, token);
            await unitOfWork.SaveChangesAsync(token);
            newAttempt.AddSelectedQuestions(questions.Select(q => q.Id));
            await mockRepository.AddSummaryAsync(new UtmeMockSummary(newAttempt.Id, command.UserId, command.TargetCutoff), token);
            await unitOfWork.SaveChangesAsync(token);
            return newAttempt;
        }, ct);

        var counts = subjects
            .Select(s => new MockSubjectCountDto(
                s.Id,
                s.Name,
                s.Id == english[0].Id ? UtmeMockScoring.EnglishQuestions : UtmeMockScoring.ScienceQuestions))
            .ToList();

        return new StartUtmeMockResponse(attempt.Id, UtmeMockScoring.TotalQuestions, command.TimeLimitMinutes, counts, command.TargetCutoff);
    }
}
