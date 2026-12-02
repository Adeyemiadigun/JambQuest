namespace JamQuest.Domain.Entities;

public class Attempt
{
    private Attempt() { } // EF Core

    public Attempt(int userId, int subjectId, int? topicId, int totalQuestions, int timeLimitMinutes)
    {
        if (subjectId <= 0) throw new ArgumentOutOfRangeException(nameof(subjectId), "A practice attempt requires a subject.");

        Initialise(userId, subjectId, topicId, totalQuestions, timeLimitMinutes);
        AttemptType = "normal";
    }

    private Attempt(int userId, int totalQuestions, int timeLimitMinutes)
    {
        Initialise(userId, subjectId: null, topicId: null, totalQuestions, timeLimitMinutes);
        AttemptType = "utme_mock";
    }

    /// <summary>
    /// A UTME mock spans four subjects, so it deliberately has no single subject FK.
    /// Per-subject performance lives on <see cref="UtmeMockSummary"/>.
    /// </summary>
    public static Attempt CreateUtmeMock(int userId, int totalQuestions, int timeLimitMinutes) =>
        new(userId, totalQuestions, timeLimitMinutes);

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public int? SubjectId { get; private set; }
    public int? TopicId { get; private set; }
    public int Score { get; private set; }
    public int TotalQuestions { get; private set; }
    public int TimeLimitMinutes { get; private set; }
    public int TimeSpentSeconds { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string AttemptType { get; private set; } = "normal";
    public int? SourceAttemptId { get; private set; }

    public User User { get; private set; } = null!;
    public Subject? Subject { get; private set; }
    public Topic? Topic { get; private set; }
    public Attempt? SourceAttempt { get; private set; }
    public ICollection<AttemptAnswer> Answers { get; private set; } = new List<AttemptAnswer>();
    public ICollection<AttemptQuestion> SelectedQuestions { get; private set; } = new List<AttemptQuestion>();

    public void MarkAsSmartRetake(int sourceAttemptId)
    {
        if (sourceAttemptId <= 0) throw new ArgumentOutOfRangeException(nameof(sourceAttemptId));
        if (IsCompleted) throw new InvalidOperationException("Cannot change attempt type after completion.");

        AttemptType = "smart_retake";
        SourceAttemptId = sourceAttemptId;
    }

    public void AddSelectedQuestions(IEnumerable<int> questionIds)
    {
        if (IsCompleted) throw new InvalidOperationException("Cannot change questions after an attempt is completed.");

        var ids = questionIds.Distinct().ToList();
        if (ids.Count == 0) throw new ArgumentException("At least one question is required.", nameof(questionIds));

        foreach (var (questionId, index) in ids.Select((id, index) => (id, index)))
        {
            if (questionId <= 0) throw new ArgumentOutOfRangeException(nameof(questionIds));
            SelectedQuestions.Add(new AttemptQuestion(Id, questionId, index));
        }
    }

    public double Percentage => TotalQuestions > 0 ? (double)Score / TotalQuestions * 100 : 0;
    public bool IsPassed => Percentage >= 60; // Domain mastery threshold
    public bool IsCompleted => CompletedAt is not null;

    public void Complete(int score, int timeSpentSeconds)
    {
        if (IsCompleted) throw new InvalidOperationException("Attempt is already completed.");
        if (score < 0 || score > TotalQuestions) throw new ArgumentOutOfRangeException(nameof(score), "Score must be between 0 and total questions.");
        if (timeSpentSeconds < 0) throw new ArgumentOutOfRangeException(nameof(timeSpentSeconds), "Time spent cannot be negative.");

        Score = score;
        TimeSpentSeconds = timeSpentSeconds;
        CompletedAt = DateTime.UtcNow;
    }

    private void Initialise(int userId, int? subjectId, int? topicId, int totalQuestions, int timeLimitMinutes)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        if (totalQuestions <= 0) throw new ArgumentException("Total questions must be greater than zero.", nameof(totalQuestions));
        if (timeLimitMinutes <= 0) throw new ArgumentException("Time limit must be greater than zero.", nameof(timeLimitMinutes));

        UserId = userId;
        SubjectId = subjectId;
        TopicId = topicId;
        TotalQuestions = totalQuestions;
        TimeLimitMinutes = timeLimitMinutes;
        Score = 0;
        TimeSpentSeconds = 0;
        StartedAt = DateTime.UtcNow;
        CompletedAt = null;
    }
}
