namespace JamQuest.Application.Features.Attempts.Commands;

public record SubmitAttemptAnswersCommand(int UserId, int AttemptId, List<SubmitAnswerDto> Answers) : IRequest<SubmitAttemptResponse>;

public record SubmitAnswerDto(int QuestionId, int? SelectedOptionId);

public class SubmitAttemptAnswersCommandHandler : IRequestHandler<SubmitAttemptAnswersCommand, SubmitAttemptResponse>
{
    private readonly IAttemptRepository _attemptRepository;
    private readonly IQuestionRepository _questionRepository;
    private readonly ISubtopicMasteryRepository _masteryRepository;
    private readonly IUserStreakRepository _streakRepository;

    public SubmitAttemptAnswersCommandHandler(
        IAttemptRepository attemptRepository,
        IQuestionRepository questionRepository,
        ISubtopicMasteryRepository masteryRepository,
        IUserStreakRepository streakRepository)
    {
        _attemptRepository = attemptRepository;
        _questionRepository = questionRepository;
        _masteryRepository = masteryRepository;
        _streakRepository = streakRepository;
    }

    public async Task<SubmitAttemptResponse> Handle(SubmitAttemptAnswersCommand command, CancellationToken ct)
    {
        var attempt = await _attemptRepository.GetByIdAsync(command.AttemptId, ct);
        if (attempt is null) throw new EntityNotFoundException("Attempt", command.AttemptId);
        if (attempt.UserId != command.UserId) throw new UnauthorizedAccessException("You do not own this attempt.");
        if (attempt.IsCompleted) throw new BusinessRuleViolationException("AttemptAlreadyCompleted", "This attempt has already been submitted.");

        var questionIds = command.Answers.Select(a => a.QuestionId).ToHashSet();
        var questions = (await _questionRepository.GetBySubjectIdAsync(attempt.SubjectId, ct))
            .Where(q => questionIds.Contains(q.Id))
            .ToList();

        var correctOptions = questions
            .SelectMany(q => q.Options.Where(o => o.IsCorrect))
            .ToDictionary(o => o.QuestionId, o => o.Id);

        int score = 0;
        var results = new List<QuestionResult>();
        var subtopicScores = new Dictionary<int, (int correct, int total, string name)>();

        foreach (var answer in command.Answers)
        {
            var q = questions.FirstOrDefault(q => q.Id == answer.QuestionId);
            if (q is null) continue;

            var isCorrect = answer.SelectedOptionId is int sel && sel == correctOptions.GetValueOrDefault(q.Id);
            if (isCorrect) score++;

            var key = q.SubtopicId;
            if (!subtopicScores.ContainsKey(key))
                subtopicScores[key] = (0, 0, q.Subtopic.Name);
            var (c, t, name) = subtopicScores[key];
            subtopicScores[key] = (c + (isCorrect ? 1 : 0), t + 1, name);

            var answerRecord = new AttemptAnswer(q.Id, answer.SelectedOptionId, 0);
            answerRecord.MarkCorrect(isCorrect);
            attempt.Answers.Add(answerRecord);

            results.Add(new QuestionResult(
                q.Id,
                q.QuestionText,
                answer.SelectedOptionId,
                correctOptions.GetValueOrDefault(q.Id),
                isCorrect,
                q.Explanation,
                q.Subtopic.Name
            ));
        }

        attempt.Complete(score, (int)(DateTime.UtcNow - attempt.StartedAt).TotalSeconds);
        await _attemptRepository.SaveChangesAsync(ct);

        double percentage = attempt.Percentage;
        bool passed = attempt.IsPassed;
        var weakTopics = new List<string>();

        foreach (var (subId, (correct, total, name)) in subtopicScores)
        {
            var subPct = total > 0 ? Math.Round((double)correct / total * 100, 1) : 0;
            var mastery = await _masteryRepository.GetByUserAndSubtopicAsync(command.UserId, subId, ct);

            if (mastery is null)
            {
                var newMastery = new SubtopicMastery(command.UserId, subId);
                newMastery.UpdateMastery((int)subPct);
                await _masteryRepository.AddAsync(newMastery, ct);
            }
            else
            {
                mastery.UpdateMastery((int)subPct);
            }

            if (subPct < 60)
                weakTopics.Add(name);
        }

        await _masteryRepository.SaveChangesAsync(ct);

        var streak = await _streakRepository.GetByUserIdAsync(command.UserId, ct);
        if (streak is null)
        {
            streak = new UserStreak(command.UserId);
            await _streakRepository.AddAsync(streak, ct);
        }
        streak.RecordActivity(DateOnly.FromDateTime(DateTime.UtcNow));
        await _streakRepository.SaveChangesAsync(ct);

        return new SubmitAttemptResponse(
            attempt.Id,
            score,
            attempt.TotalQuestions,
            percentage,
            passed,
            results,
            weakTopics
        );
    }
}
