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
                    q.Subtopic?.Name ?? "Unknown"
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
