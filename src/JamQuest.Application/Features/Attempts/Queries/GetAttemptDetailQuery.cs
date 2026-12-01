namespace JamQuest.Application.Features.Attempts.Queries;

public record GetAttemptDetailQuery(int UserId, int AttemptId) : IRequest<AttemptDetail?>;

public class GetAttemptDetailQueryHandler : IRequestHandler<GetAttemptDetailQuery, AttemptDetail?>
{
    private readonly IAttemptRepository _attemptRepository;

    public GetAttemptDetailQueryHandler(IAttemptRepository attemptRepository)
    {
        _attemptRepository = attemptRepository;
    }

    public async Task<AttemptDetail?> Handle(GetAttemptDetailQuery query, CancellationToken ct)
    {
        var attempt = await _attemptRepository.GetByIdReadOnlyAsync(query.AttemptId, ct);
        if (attempt is null) return null;
        if (attempt.UserId != query.UserId) throw new ForbiddenException("You do not own this attempt.");

        var results = attempt.Answers
            .Where(a => a.Question is not null)
            .OrderBy(a => a.Id)
            .Select(a =>
            {
                var q = a.Question;
                var correctOptionId = q.Options.FirstOrDefault(o => o.IsCorrect)?.Id ?? 0;
                return new QuestionResult(
                    q.Id,
                    q.QuestionText,
                    a.SelectedOptionId,
                    correctOptionId,
                    a.IsCorrect,
                    q.Explanation,
                    q.Topic?.Name ?? "Unknown",
                    a.TimeTakenSeconds,
                    a.TimeTakenSeconds > 0
                        ? (a.IsCorrect
                            ? (a.TimeTakenSeconds < 40 ? "fast_right" : "slow_right")
                            : (a.TimeTakenSeconds < 40 ? "fast_wrong" : "slow_wrong"))
                        : null,
                    a.TimeTakenSeconds > 0
                        ? (a.IsCorrect
                            ? (a.TimeTakenSeconds < 40
                                ? "Maintain this pace with mixed timed drills."
                                : "Use timed speed drills to improve pace without losing accuracy.")
                            : (a.TimeTakenSeconds < 40
                                ? "Review the question stem and JAMB distractors before repeating it."
                                : "Study the concept and worked example first, then retry a similar question."))
                        : null
                );
            })
            .ToList();

        return new AttemptDetail(
            attempt.Id,
            attempt.Score,
            attempt.TotalQuestions,
            attempt.Percentage,
            attempt.IsPassed,
            attempt.StartedAt,
            attempt.CompletedAt,
            results
        );
    }
}
