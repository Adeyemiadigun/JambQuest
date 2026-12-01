namespace JamQuest.Application.Features.Attempts.Commands;

public record SubmitAttemptAnswersCommand(int UserId, int AttemptId, List<SubmitAnswerDto> Answers) : IRequest<SubmitAttemptResponse>;

public record SubmitAnswerDto(int QuestionId, int? SelectedOptionId);

public class SubmitAttemptAnswersCommandHandler : IRequestHandler<SubmitAttemptAnswersCommand, SubmitAttemptResponse>
{
    public const int TimeLimitGraceSeconds = 60;

    private readonly IAttemptRepository _attemptRepository;
    private readonly IQuestionRepository _questionRepository;
    private readonly ISubtopicMasteryRepository _masteryRepository;
    private readonly IUserStreakRepository _streakRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitAttemptAnswersCommandHandler(
        IAttemptRepository attemptRepository,
        IQuestionRepository questionRepository,
        ISubtopicMasteryRepository masteryRepository,
        IUserStreakRepository streakRepository,
        IUnitOfWork unitOfWork)
    {
        _attemptRepository = attemptRepository;
        _questionRepository = questionRepository;
        _masteryRepository = masteryRepository;
        _streakRepository = streakRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<SubmitAttemptResponse> Handle(SubmitAttemptAnswersCommand command, CancellationToken ct)
    {
        var attempt = await _attemptRepository.GetByIdAsync(command.AttemptId, ct);
        if (attempt is null) throw new EntityNotFoundException("Attempt", command.AttemptId);
        if (attempt.UserId != command.UserId) throw new ForbiddenException("You do not own this attempt.");
        if (attempt.IsCompleted) throw new ConflictException("This attempt has already been submitted.");

        var timeSpentSeconds = Math.Max(0, (int)(DateTime.UtcNow - attempt.StartedAt).TotalSeconds);
        var maxAllowedSeconds = (attempt.TimeLimitMinutes * 60) + TimeLimitGraceSeconds;
        if (timeSpentSeconds > maxAllowedSeconds)
        {
            throw new BusinessRuleViolationException(
                "AttemptTimeLimitExceeded",
                $"This attempt exceeded its {attempt.TimeLimitMinutes}-minute time limit.");
        }

        if (command.Answers is null || command.Answers.Count == 0)
            throw new BusinessRuleViolationException("EmptyAnswers", "At least one answer must be submitted.");

        var questionIds = command.Answers.Select(a => a.QuestionId).ToHashSet();
        if (questionIds.Count != command.Answers.Count)
            throw new BusinessRuleViolationException("DuplicateAnswers", "Each question may only be answered once per attempt.");

        if (command.Answers.Count > attempt.TotalQuestions)
            throw new BusinessRuleViolationException("TooManyAnswers", "Submitted answers exceed the total questions for this attempt.");

        var questions = await _questionRepository.GetByIdsForAttemptAsync(
            attempt.SubjectId,
            attempt.SubtopicId,
            questionIds,
            ct);

        var questionsById = questions.ToDictionary(q => q.Id);
        if (questionsById.Count != questionIds.Count)
            throw new BusinessRuleViolationException("InvalidQuestion", "One or more submitted questions do not belong to this attempt.");

        var correctOptions = questions
            .SelectMany(q => q.Options.Where(o => o.IsCorrect))
            .ToDictionary(o => o.QuestionId, o => o.Id);

        int score = 0;
        var results = new List<QuestionResult>(command.Answers.Count);
        var subtopicScores = new Dictionary<int, (int correct, int answered, string name)>();

        foreach (var answer in command.Answers)
        {
            var q = questionsById[answer.QuestionId];

            if (answer.SelectedOptionId is int selectedId && !q.Options.Any(o => o.Id == selectedId))
            {
                throw new BusinessRuleViolationException(
                    "InvalidOption",
                    $"Selected option {selectedId} does not belong to question {q.Id}.");
            }

            var correctOptionId = correctOptions.GetValueOrDefault(q.Id);
            var isCorrect = answer.SelectedOptionId is int sel && sel == correctOptionId;
            if (isCorrect) score++;

            var key = q.SubtopicId;
            var subtopicName = q.Subtopic?.Name ?? "Unknown";
            if (!subtopicScores.ContainsKey(key))
                subtopicScores[key] = (0, 0, subtopicName);
            var (c, a, name) = subtopicScores[key];
            subtopicScores[key] = (c + (isCorrect ? 1 : 0), a + 1, name);

            var answerRecord = new AttemptAnswer(q.Id, answer.SelectedOptionId, 0);
            answerRecord.MarkCorrect(isCorrect);
            attempt.Answers.Add(answerRecord);

            results.Add(new QuestionResult(
                q.Id,
                q.QuestionText,
                answer.SelectedOptionId,
                correctOptionId,
                isCorrect,
                q.Explanation,
                subtopicName
            ));
        }

        attempt.Complete(score, timeSpentSeconds);

        double percentage = attempt.Percentage;
        bool passed = attempt.IsPassed;
        var weakTopics = new List<string>();

        // Batch-fetch existing masteries to avoid N+1 round trips.
        var existingMasteries = (await _masteryRepository.GetByUserAndSubtopicsAsync(
                command.UserId,
                subtopicScores.Keys.ToList(),
                ct))
            .ToDictionary(m => m.SubtopicId);

        // For subject-wide attempts, fetch per-subtopic bank counts so answering 1 easy question cannot game 100% mastery.
        Dictionary<int, int>? subtopicBankCounts = null;
        if (!attempt.SubtopicId.HasValue && subtopicScores.Count > 0)
        {
            subtopicBankCounts = await _questionRepository.GetCountsBySubtopicsAsync(subtopicScores.Keys.ToList(), ct);
        }

        foreach (var (subId, (correct, answered, name)) in subtopicScores)
        {
            // Denominator is the full subtopic attempt size (subtopic mode) or at least min(5, subtopic bank size) in subject mode.
            var denominator = attempt.SubtopicId.HasValue
                ? Math.Max(answered, attempt.TotalQuestions)
                : Math.Max(answered, Math.Min(5, subtopicBankCounts?.GetValueOrDefault(subId, answered) ?? answered));

            var subPct = denominator > 0 ? Math.Round((double)correct / denominator * 100, 1) : 0;
            var roundedPct = (int)Math.Round(subPct, MidpointRounding.AwayFromZero);

            if (!existingMasteries.TryGetValue(subId, out var mastery))
            {
                var newMastery = new SubtopicMastery(command.UserId, subId);
                newMastery.UpdateMastery(roundedPct);
                await _masteryRepository.AddAsync(newMastery, ct);
            }
            else
            {
                mastery.UpdateMastery(roundedPct);
            }

            if (subPct < 60)
                weakTopics.Add(name);
        }

        var streak = await _streakRepository.GetByUserIdAsync(command.UserId, ct);
        if (streak is null)
        {
            streak = new UserStreak(command.UserId);
            await _streakRepository.AddAsync(streak, ct);
        }
        streak.RecordActivity(DateOnly.FromDateTime(DateTime.UtcNow));

        await _unitOfWork.CommitAsync(ct);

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
