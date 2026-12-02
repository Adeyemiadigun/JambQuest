namespace JamQuest.Application.Features.Attempts.Commands;

public record SubmitAttemptAnswersCommand(int UserId, int AttemptId, List<SubmitAnswerDto> Answers) : IRequest<SubmitAttemptResponse>;

public record SubmitAnswerDto(int QuestionId, int? SelectedOptionId, int TimeTakenSeconds = 0);

public class SubmitAttemptAnswersCommandHandler : IRequestHandler<SubmitAttemptAnswersCommand, SubmitAttemptResponse>
{
    public const int TimeLimitGraceSeconds = 60;

    private readonly IAttemptRepository _attemptRepository;
    private readonly IQuestionRepository _questionRepository;
    private readonly ITopicMasteryRepository _masteryRepository;
    private readonly IUserStreakRepository _streakRepository;
    private readonly IMistakeBankRepository _mistakeBankRepository;
    private readonly IUtmeMockRepository _utmeMockRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitAttemptAnswersCommandHandler(
        IAttemptRepository attemptRepository,
        IQuestionRepository questionRepository,
        ITopicMasteryRepository masteryRepository,
        IUserStreakRepository streakRepository,
        IMistakeBankRepository mistakeBankRepository,
        IUtmeMockRepository utmeMockRepository,
        IUnitOfWork unitOfWork)
    {
        _attemptRepository = attemptRepository;
        _questionRepository = questionRepository;
        _masteryRepository = masteryRepository;
        _streakRepository = streakRepository;
        _mistakeBankRepository = mistakeBankRepository;
        _utmeMockRepository = utmeMockRepository;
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
        var assignedQuestionIds = attempt.SelectedQuestions.Select(aq => aq.QuestionId).ToHashSet();
        if (assignedQuestionIds.Count > 0 && questionIds.Any(id => !assignedQuestionIds.Contains(id)))
            throw new BusinessRuleViolationException("InvalidQuestion", "One or more submitted questions were not assigned to this attempt.");
        if (questionIds.Count != command.Answers.Count)
            throw new BusinessRuleViolationException("DuplicateAnswers", "Each question may only be answered once per attempt.");

        if (command.Answers.Count > attempt.TotalQuestions)
            throw new BusinessRuleViolationException("TooManyAnswers", "Submitted answers exceed the total questions for this attempt.");

        List<Question> mockAssignedQuestions;
        List<Question> questions;
        if (attempt.AttemptType == "utme_mock")
        {
            var mockIdsToFetch = assignedQuestionIds.Count > 0 ? assignedQuestionIds : questionIds;
            mockAssignedQuestions = await _questionRepository.GetByIdsForMockAttemptAsync(mockIdsToFetch, ct);
            questions = mockAssignedQuestions.Where(q => questionIds.Contains(q.Id)).ToList();
        }
        else
        {
            mockAssignedQuestions = [];
            questions = await _questionRepository.GetByIdsForAttemptAsync(
                attempt.SubjectId!.Value,
                attempt.TopicId,
                questionIds,
                ct);
        }

        var questionsById = questions.ToDictionary(q => q.Id);
        if (questionsById.Count != questionIds.Count)
            throw new BusinessRuleViolationException("InvalidQuestion", "One or more submitted questions do not belong to this attempt.");

        var correctOptions = questions
            .SelectMany(q => q.Options.Where(o => o.IsCorrect))
            .ToDictionary(o => o.QuestionId, o => o.Id);

        int score = 0;
        var results = new List<QuestionResult>(command.Answers.Count);
        var topicScores = new Dictionary<int, (int correct, int answered, string name)>();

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

            var key = q.TopicId;
            var topicName = q.Topic?.Name ?? "Unknown";
            if (!topicScores.ContainsKey(key))
                topicScores[key] = (0, 0, topicName);
            var (c, a, name) = topicScores[key];
            topicScores[key] = (c + (isCorrect ? 1 : 0), a + 1, name);

            var answerRecord = new AttemptAnswer(
                q.Id,
                answer.SelectedOptionId,
                Math.Max(0, answer.TimeTakenSeconds));
            answerRecord.MarkCorrect(isCorrect);
            attempt.Answers.Add(answerRecord);

            var (diagnosis, practiceAction) = GetSpeedAccuracyDiagnosis(
                isCorrect,
                answer.TimeTakenSeconds);

            results.Add(new QuestionResult(
                q.Id,
                q.QuestionText,
                answer.SelectedOptionId,
                correctOptionId,
                isCorrect,
                q.Explanation,
                topicName,
                Math.Max(0, answer.TimeTakenSeconds),
                diagnosis,
                practiceAction
            ));
        }

        var utcNow = DateTime.UtcNow;
        var utcToday = DateOnly.FromDateTime(utcNow);
        var correctQuestionIds = command.Answers
            .Where(a => a.SelectedOptionId is int selectedId
                && selectedId == correctOptions.GetValueOrDefault(a.QuestionId))
            .Select(a => a.QuestionId)
            .Distinct()
            .ToList();
        var correctModelIds = correctQuestionIds
            .SelectMany(id => questionsById[id].ModelInstances.Select(mi => mi.QuestionModelId))
            .Distinct()
            .ToList();

        var activeMistakes = correctQuestionIds.Count > 0
            ? await _mistakeBankRepository.GetActiveForUserMatchingQuestionsOrModelsAsync(
                command.UserId,
                correctQuestionIds,
                correctModelIds,
                ct) ?? []
            : [];
        var newMistakesCount = 0;
        var updatedMistakesCount = 0;
        var resolvedMistakesCount = 0;

        var missedQuestionIds = command.Answers
            .Where(a => !(a.SelectedOptionId is int selectedId
                && selectedId == correctOptions.GetValueOrDefault(a.QuestionId)))
            .Select(a => a.QuestionId)
            .Distinct()
            .ToList();

        var existingMistakesByQuestionId = missedQuestionIds.Count > 0
            ? (await _mistakeBankRepository.GetByUserAndQuestionsAsync(command.UserId, missedQuestionIds, ct) ?? [])
                .ToDictionary(m => m.QuestionId)
            : new Dictionary<int, MistakeBankEntry>();

        foreach (var answer in command.Answers)
        {
            var question = questionsById[answer.QuestionId];
            var isCorrect = answer.SelectedOptionId is int selectedId
                && selectedId == correctOptions.GetValueOrDefault(question.Id);

            if (!isCorrect)
            {
                if (!existingMistakesByQuestionId.TryGetValue(question.Id, out var existing))
                {
                    var created = new MistakeBankEntry(command.UserId, question.Id, question.TopicId, utcNow);
                    await _mistakeBankRepository.AddAsync(created, ct);
                    existingMistakesByQuestionId[question.Id] = created;
                    newMistakesCount++;
                }
                else
                {
                    existing.RecordMiss(utcNow);
                    updatedMistakesCount++;
                }
            }
            else
            {
                var submittedModelIds = question.ModelInstances
                    .Select(mi => mi.QuestionModelId)
                    .ToHashSet();

                foreach (var mistake in activeMistakes
                    .Where(m => m.QuestionId == question.Id
                        || submittedModelIds.Overlaps(m.Question.ModelInstances.Select(mi => mi.QuestionModelId))))
                {
                    var resolved = mistake.RecordCorrect(utcToday, utcNow);
                    updatedMistakesCount++;
                    if (resolved)
                        resolvedMistakesCount++;
                }
            }
        }

        attempt.Complete(score, timeSpentSeconds);

        double percentage = attempt.Percentage;
        bool passed = attempt.IsPassed;
        var weakTopics = new List<string>();

        // Batch-fetch existing masteries to avoid N+1 round trips.
        var existingMasteries = (await _masteryRepository.GetByUserAndTopicsAsync(
                command.UserId,
                topicScores.Keys.ToList(),
                ct))
            .ToDictionary(m => m.TopicId);

        // For subject-wide attempts, fetch per-topic bank counts so answering 1 easy question cannot game 100% mastery.
        Dictionary<int, int>? topicBankCounts = null;
        if (!attempt.TopicId.HasValue && topicScores.Count > 0)
        {
            topicBankCounts = await _questionRepository.GetCountsByTopicsAsync(topicScores.Keys.ToList(), ct);
        }

        foreach (var (topicId, (correct, answered, name)) in topicScores)
        {
            // Denominator is the full topic attempt size (topic mode) or at least min(5, topic bank size) in subject mode.
            var denominator = attempt.TopicId.HasValue
                ? Math.Max(answered, attempt.TotalQuestions)
                : Math.Max(answered, Math.Min(5, topicBankCounts?.GetValueOrDefault(topicId, answered) ?? answered));

            var subPct = denominator > 0 ? Math.Round((double)correct / denominator * 100, 1) : 0;
            var roundedPct = (int)Math.Round(subPct, MidpointRounding.AwayFromZero);

            if (!existingMasteries.TryGetValue(topicId, out var mastery))
            {
                var newMastery = new TopicMastery(command.UserId, topicId);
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

        UtmeMockSummaryDto? mockSummary = null;
        if (attempt.AttemptType == "utme_mock")
        {
            var submittedByQuestion = command.Answers.ToDictionary(a => a.QuestionId);
            var subjectScores = UtmeMockScoring.Project(
                mockAssignedQuestions
                    .GroupBy(q => new { q.Topic.SubjectId, q.Topic.Subject.Name })
                    .Select(g => new SubjectPerformance(
                        g.Key.SubjectId,
                        g.Key.Name,
                        g.Count(q => submittedByQuestion.TryGetValue(q.Id, out var answer)
                            && answer.SelectedOptionId.HasValue
                            && q.Options.Any(option => option.IsCorrect && option.Id == answer.SelectedOptionId.Value)),
                        g.Count())));

            var elapsedSeconds = 0;
            var timedAnswers = new List<(int ElapsedSeconds, bool IsCorrect)>();
            foreach (var assigned in attempt.SelectedQuestions.OrderBy(q => q.OrderIndex))
            {
                if (!submittedByQuestion.TryGetValue(assigned.QuestionId, out var answer) || answer.TimeTakenSeconds <= 0)
                    continue;

                elapsedSeconds += answer.TimeTakenSeconds;
                var q = mockAssignedQuestions.Single(question => question.Id == assigned.QuestionId);
                var correctOptionId = q.Options.FirstOrDefault(option => option.IsCorrect)?.Id;
                timedAnswers.Add((elapsedSeconds,
                    answer.SelectedOptionId.HasValue && answer.SelectedOptionId.Value == correctOptionId));
            }

            if (attempt.AttemptType == "utme_mock" && timedAnswers.Count == 0)
                throw new BusinessRuleViolationException("MockTimingUnavailable", "No timed answers were submitted for this mock attempt; fatigue diagnosis is unavailable.");

            var (firstAccuracy, lastAccuracy) = UtmeMockScoring.FatigueWindows(
                timedAnswers,
                attempt.TimeLimitMinutes);

            mockSummary = await _utmeMockRepository.CompleteSummaryAsync(
                attempt.Id,
                command.UserId,
                UtmeMockScoring.TotalProjected(subjectScores),
                firstAccuracy,
                lastAccuracy,
                timedAnswers.Count,
                System.Text.Json.JsonSerializer.Serialize(subjectScores.Select(s => new
                {
                    s.SubjectId,
                    Name = s.SubjectName,
                    s.Correct,
                    s.Total,
                    s.Percentage,
                    s.ProjectedContribution
                })),
                ct);
        }

        await _unitOfWork.CommitAsync(ct);

        var timingDiagnostics = BuildTimingDiagnostics(results);

        return new SubmitAttemptResponse(
            attempt.Id,
            score,
            attempt.TotalQuestions,
            percentage,
            passed,
            results,
            weakTopics,
            timingDiagnostics,
            [],
            [],
            !passed,
            newMistakesCount,
            updatedMistakesCount,
            resolvedMistakesCount,
            mockSummary
        );
    }

    private const int FastThresholdSeconds = 40;

    private static (string? Diagnosis, string? PracticeAction) GetSpeedAccuracyDiagnosis(
        bool isCorrect,
        int timeTakenSeconds)
    {
        if (timeTakenSeconds <= 0)
            return (null, null);

        var isFast = timeTakenSeconds < FastThresholdSeconds;
        if (isFast && isCorrect)
            return ("fast_right", "Maintain this pace with mixed timed drills.");
        if (!isFast && isCorrect)
            return ("slow_right", "Use timed speed drills to improve pace without losing accuracy.");
        if (isFast)
            return ("fast_wrong", "Review the question stem and JAMB distractors before repeating it.");

        return ("slow_wrong", "Study the concept and worked example first, then retry a similar question.");
    }

    private static List<AttemptTimingSummaryDto> BuildTimingDiagnostics(IReadOnlyCollection<QuestionResult> results)
    {
        var categorized = results
            .Where(r => r.SpeedAccuracyDiagnosis is not null)
            .GroupBy(r => r.SpeedAccuracyDiagnosis!)
            .Select(g =>
            {
                var sample = g.First();
                var action = sample.PracticeAction ?? "Review this answer type with guided practice.";
                var diagnosis = g.Key switch
                {
                    "fast_right" => "Strong exam fluency",
                    "slow_right" => "Correct but pace needs work",
                    "fast_wrong" => "Likely guessing or distractor trap",
                    "slow_wrong" => "Concept block and clock pressure",
                    _ => "Mixed performance"
                };
                return new AttemptTimingSummaryDto(g.Key, g.Count(), diagnosis, action);
            })
            .OrderByDescending(c => c.QuestionCount)
            .ToList();

        return categorized;
    }
}
