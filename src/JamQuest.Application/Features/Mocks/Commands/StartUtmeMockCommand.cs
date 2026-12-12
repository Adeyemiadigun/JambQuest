using JamQuest.Application.Interfaces;
using JamQuest.Domain.Services;

namespace JamQuest.Application.Features.Mocks.Commands;

public record StartUtmeMockCommand(
    int UserId,
    List<int> SubjectIds,
    int? TargetCutoff,
    int? TimeLimitMinutes,
    int? Seed) : IRequest<StartUtmeMockResponse>;

/// <summary>
/// Builds a UTME mock from whatever the question bank can actually supply.
/// A full paper is English (60) plus three other subjects (40 each) on a
/// 120-minute clock; when the bank holds fewer subjects or fewer questions the
/// paper shrinks and the clock scales with it, so the student still sits a
/// proportional timed paper instead of being blocked.
/// </summary>
public sealed class StartUtmeMockCommandHandler(
    ISubjectRepository subjectRepository,
    IUtmeMockRepository mockRepository,
    IAttemptRepository attemptRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<StartUtmeMockCommand, StartUtmeMockResponse>
{
    /// <summary>The canonical UTME paper: English plus three other subjects.</summary>
    public const int MaxMockSubjects = 4;

    public async Task<StartUtmeMockResponse> Handle(StartUtmeMockCommand command, CancellationToken ct)
    {
        if (command.SubjectIds is null
            || command.SubjectIds.Count < 1
            || command.SubjectIds.Count > MaxMockSubjects
            || command.SubjectIds.Distinct().Count() != command.SubjectIds.Count)
            throw new BusinessRuleViolationException(
                "InvalidMockSubjectSet",
                $"A UTME mock needs between 1 and {MaxMockSubjects} distinct subjects.");

        if (command.TargetCutoff is < 0 or > 400)
            throw new BusinessRuleViolationException("InvalidTargetCutoff", "Target cutoff must be between 0 and 400.");

        var subjects = await subjectRepository.GetByIdsAsync(command.SubjectIds, ct);
        if (subjects.Count != command.SubjectIds.Count)
            throw new BusinessRuleViolationException("InvalidMockSubjectSet", "One or more selected subjects are inactive or missing.");

        var english = subjects.Where(IsEnglish).ToList();
        if (english.Count > 1)
            throw new BusinessRuleViolationException("InvalidMockSubjectSet", "Only one English subject can be part of a mock.");

        MockQuestionSelection selection;
        try
        {
            selection = await mockRepository.SelectWeightedMockQuestionsAsync(command.SubjectIds, command.Seed, ct);
        }
        catch (InvalidOperationException ex)
        {
            throw new BusinessRuleViolationException("MockInsufficientQuestions", ex.Message);
        }

        var totalQuestions = selection.TotalQuestions;
        if (totalQuestions == 0)
            throw new BusinessRuleViolationException("MockInsufficientQuestions", "The selected subjects contain no questions.");

        var recommendedMinutes = UtmeMockScoring.RecommendedTimeLimitMinutes(totalQuestions);
        var timeLimitMinutes = command.TimeLimitMinutes ?? recommendedMinutes;
        if (timeLimitMinutes < UtmeMockScoring.MinimumMockTimeLimitMinutes || timeLimitMinutes > recommendedMinutes)
        {
            var window = recommendedMinutes == UtmeMockScoring.MinimumMockTimeLimitMinutes
                ? $"exactly {recommendedMinutes} minutes"
                : $"between {UtmeMockScoring.MinimumMockTimeLimitMinutes} and {recommendedMinutes} minutes";
            throw new BusinessRuleViolationException(
                "InvalidMockTimeLimit",
                $"This mock has {totalQuestions} questions, so it runs {window}.");
        }

        var attempt = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var newAttempt = Attempt.CreateUtmeMock(command.UserId, totalQuestions, timeLimitMinutes);
            await attemptRepository.AddAsync(newAttempt, token);
            await unitOfWork.SaveChangesAsync(token);
            newAttempt.AddSelectedQuestions(selection.Questions.Select(q => q.Id));
            await mockRepository.AddSummaryAsync(new UtmeMockSummary(newAttempt.Id, command.UserId, command.TargetCutoff), token);
            await unitOfWork.SaveChangesAsync(token);
            return newAttempt;
        }, ct);

        var subjectsById = subjects.ToDictionary(s => s.Id);
        var counts = selection.Plans
            .Select(plan => new MockSubjectCountDto(
                plan.SubjectId,
                subjectsById.TryGetValue(plan.SubjectId, out var subject) ? subject.Name : "Unknown",
                plan.PlannedQuestions))
            .ToList();

        return new StartUtmeMockResponse(
            attempt.Id,
            totalQuestions,
            timeLimitMinutes,
            counts,
            command.TargetCutoff,
            UtmeMockScoring.IsFullMock(counts.Count, totalQuestions));
    }

    private static bool IsEnglish(Subject subject) =>
        subject.Code.Equals("ENG", StringComparison.OrdinalIgnoreCase)
        || subject.Name.Contains("English", StringComparison.OrdinalIgnoreCase);
}
