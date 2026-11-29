namespace JamQuest.Application.Features.Attempts.Queries;

public record GetAttemptDetailQuery(int UserId, int AttemptId) : IRequest<AttemptDetail?>;

public class GetAttemptDetailQueryHandler : IRequestHandler<GetAttemptDetailQuery, AttemptDetail?>
{
    private readonly IAttemptRepository _attemptRepository;
    private readonly IQuestionRepository _questionRepository;

    public GetAttemptDetailQueryHandler(IAttemptRepository attemptRepository, IQuestionRepository questionRepository)
    {
        _attemptRepository = attemptRepository;
        _questionRepository = questionRepository;
    }

    public async Task<AttemptDetail?> Handle(GetAttemptDetailQuery query, CancellationToken ct)
    {
        var attempt = await _attemptRepository.GetByIdAsync(query.AttemptId, ct);
        if (attempt is null || attempt.UserId != query.UserId) return null;

        var questions = await _questionRepository.GetBySubjectIdAsync(attempt.SubjectId, ct);
        var questionDict = questions.ToDictionary(q => q.Id);
        var correctOptions = questions
            .SelectMany(q => q.Options.Where(o => o.IsCorrect))
            .ToDictionary(o => o.QuestionId, o => o.Id);

        var results = attempt.Answers.Select(a =>
        {
            var q = questionDict.GetValueOrDefault(a.QuestionId);
            if (q is null) return null;
            var isCorrect = a.SelectedOptionId is int sel && sel == correctOptions.GetValueOrDefault(q.Id);
            return new QuestionResult(
                q.Id,
                q.QuestionText,
                a.SelectedOptionId,
                correctOptions.GetValueOrDefault(q.Id),
                isCorrect,
                q.Explanation,
                q.Subtopic.Name
            );
        }).Where(r => r is not null).Cast<QuestionResult>().ToList();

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
