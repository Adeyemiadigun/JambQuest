using System.Globalization;
using FluentAssertions;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using JamQuest.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Tests;

[Collection(PostgresCollection.Name)]
public sealed class StudentMetricGraphTests : IAsyncLifetime
{
    private readonly AppDbContext _db;
    private readonly AttemptRepository _repo;

    public StudentMetricGraphTests(PostgresFixture fixture)
    {
        _db = fixture.CreateDbContext();
        _repo = new AttemptRepository(_db);
    }

    public async Task InitializeAsync() => await _db.Database.MigrateAsync();

    public Task DisposeAsync()
    {
        _db.Dispose();
        return Task.CompletedTask;
    }

    [DockerFact]
    public async Task GetScoreTrend_ReturnsZeroFilledBucketsForEmptyRange()
    {
        var userId = await SeedUserAsync();

        var from = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 1, 8, 0, 0, 0, DateTimeKind.Utc);

        var buckets = await _repo.GetScoreTrendAsync(
            userId: userId,
            subjectId: null,
            topicId: null,
            fromUtc: from,
            toUtc: to,
            granularity: "day",
            attemptType: "practice",
            outcome: "all",
            CancellationToken.None);

        buckets.Should().HaveCount(8);
        buckets.Should().OnlyContain(b => b.AttemptCount == 0 && b.QuestionCount == 0 && b.AverageScore == 0);
        buckets[0].Period.Should().Be("2026-01-01");
        buckets[^1].Period.Should().Be("2026-01-08");
    }

    [DockerFact]
    public async Task GetAttemptVolume_SplitsPassedAndFailedAttempts()
    {
        var (userId, subjectId, topicId) = await SeedCurriculumAsync();
        var utcToday = DateTime.UtcNow.Date;

        await AddAttemptAsync(userId, subjectId, topicId, score: 7, timeSpentSeconds: 600, utcToday);
        await AddAttemptAsync(userId, subjectId, topicId, score: 5, timeSpentSeconds: 500, utcToday.AddMinutes(-3));

        var buckets = await _repo.GetAttemptVolumeAsync(
            userId: userId,
            subjectId: null,
            topicId: null,
            fromUtc: utcToday.AddDays(-1),
            toUtc: utcToday.AddDays(1),
            granularity: "day",
            attemptType: "practice",
            CancellationToken.None);

        var bucket = buckets.Single(b => b.Period == utcToday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        bucket.TotalAttempts.Should().Be(2);
        bucket.Passed.Should().Be(1);
        bucket.Failed.Should().Be(1);
    }

    [DockerFact]
    public async Task GetAccuracyTrend_CountsCorrectAnswersAcrossAttempt()
    {
        var (userId, subjectId, topicId) = await SeedCurriculumAsync();
        var utcToday = DateTime.UtcNow.Date;

        var question = new Question(
            topicId: topicId,
            questionText: "Which quantity is a vector?",
            explanation: "Velocity has direction.",
            imageUrl: null,
            difficulty: QuestionDifficulty.Medium,
            year: 2024,
            source: "JAMB",
            examReference: $"Q-{Guid.NewGuid():N}",
            hasDiagram: false,
            diagramDescription: null,
            options: new List<QuestionOption>
            {
                new("A", "Velocity", true),
                new("B", "Speed", false)
            });
        _db.Questions.Add(question);
        await _db.SaveChangesAsync();

        var attempt = new Attempt(userId, subjectId, topicId, totalQuestions: 10, timeLimitMinutes: 10);
        attempt.Complete(7, 600);
        EntityTestHelpers.SetPrivateProperty(attempt, nameof(Attempt.CompletedAt), utcToday.AddMinutes(-2));

        attempt.Answers.Add(new AttemptAnswer(question.Id, question.Options.First(o => o.IsCorrect).Id, 30));
        attempt.Answers.Add(new AttemptAnswer(question.Id, question.Options.First(o => !o.IsCorrect).Id, 20));
        attempt.Answers.First().MarkCorrect(true);
        attempt.Answers.Last().MarkCorrect(false);

        _db.Attempts.Add(attempt);
        await _db.SaveChangesAsync();

        var buckets = await _repo.GetAccuracyTrendAsync(
            userId: userId,
            subjectId: null,
            topicId: null,
            fromUtc: utcToday.AddDays(-1),
            toUtc: utcToday.AddDays(1),
            granularity: "day",
            attemptType: "practice",
            CancellationToken.None);

        var bucket = buckets.Single(b => b.Period == utcToday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        bucket.QuestionsAnswered.Should().Be(2);
        bucket.CorrectAnswers.Should().Be(1);
        bucket.Accuracy.Should().Be(50.0);
    }

    [DockerFact]
    public async Task GetStudyTime_SumsSecondsAndIgnoresZeroSecondAttempts()
    {
        var (userId, subjectId, topicId) = await SeedCurriculumAsync();
        var utcToday = DateTime.UtcNow.Date;

        await AddAttemptAsync(userId, subjectId, topicId, score: 5, timeSpentSeconds: 0, utcToday.AddMinutes(-5));
        await AddAttemptAsync(userId, subjectId, topicId, score: 7, timeSpentSeconds: 600, utcToday.AddMinutes(-1));

        var buckets = await _repo.GetStudyTimeAsync(
            userId: userId,
            subjectId: null,
            topicId: null,
            fromUtc: utcToday.AddDays(-1),
            toUtc: utcToday.AddDays(1),
            granularity: "day",
            attemptType: "practice",
            CancellationToken.None);

        var bucket = buckets.Single(b => b.Period == utcToday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        bucket.QuestionCount.Should().Be(1);
        bucket.TotalSeconds.Should().Be(600);
    }

    [DockerFact]
    public async Task GetMasteryByTopic_OrdersByBestScoreDescending()
    {
        var userId = await SeedUserAsync();
        var (subjectId, topicIds) = await SeedSubjectWithTopicsAsync("Kinematics", "Vectors", "Friction");

        await AddMasteryAsync(userId, topicIds[1], 50, 80); // 2 attempts, best 80
        await AddMasteryAsync(userId, topicIds[2], 60);     // 1 attempt, best 60
        await AddMasteryAsync(userId, topicIds[0], 40);     // 1 attempt, best 40

        var topics = await _repo.GetMasteryByTopicAsync(
            userId: userId,
            subjectId: subjectId,
            fromUtc: new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            toUtc: DateTime.UtcNow,
            CancellationToken.None);

        topics.Should().HaveCount(3);
        topics.Select(t => t.TopicId).Should().ContainInOrder(topicIds[1], topicIds[2], topicIds[0]);
        topics[0].BestScore.Should().Be(80);
        topics[0].Mastered.Should().BeTrue();
        topics[1].BestScore.Should().Be(60);
        topics[1].Mastered.Should().BeTrue();
        topics[2].BestScore.Should().Be(40);
        topics[2].Mastered.Should().BeFalse();
    }

    [DockerFact]
    public async Task GetMasteryByTopic_FiltersBySubject()
    {
        var userId = await SeedUserAsync();
        var (physicsId, physicsTopics) = await SeedSubjectWithTopicsAsync("Optics");
        var (_, chemistryTopics) = await SeedSubjectWithTopicsAsync("Bonding");

        await AddMasteryAsync(userId, physicsTopics[0], 80);
        await AddMasteryAsync(userId, chemistryTopics[0], 90);

        var topics = await _repo.GetMasteryByTopicAsync(
            userId: userId,
            subjectId: physicsId,
            fromUtc: new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            toUtc: DateTime.UtcNow,
            CancellationToken.None);

        topics.Should().ContainSingle();
        topics[0].TopicId.Should().Be(physicsTopics[0]);
        topics[0].TopicName.Should().Be("Optics");
    }

    [DockerFact]
    public async Task GetScoreTrend_AppliesOutcomeFilter()
    {
        var (userId, subjectId, topicId) = await SeedCurriculumAsync();
        var utcToday = DateTime.UtcNow.Date;

        await AddAttemptAsync(userId, subjectId, topicId, score: 7, timeSpentSeconds: 600, utcToday);
        await AddAttemptAsync(userId, subjectId, topicId, score: 5, timeSpentSeconds: 500, utcToday.AddMinutes(-1));

        var passed = await _repo.GetScoreTrendAsync(
            userId, null, null, utcToday.AddDays(-1), utcToday.AddDays(1), "day", "practice", "passed", CancellationToken.None);
        var failed = await _repo.GetScoreTrendAsync(
            userId, null, null, utcToday.AddDays(-1), utcToday.AddDays(1), "day", "practice", "failed", CancellationToken.None);

        var key = utcToday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        passed.Single(b => b.Period == key).AttemptCount.Should().Be(1);
        passed.Single(b => b.Period == key).AverageScore.Should().Be(70.0);
        failed.Single(b => b.Period == key).AttemptCount.Should().Be(1);
        failed.Single(b => b.Period == key).AverageScore.Should().Be(50.0);
    }

    [DockerFact]
    public async Task GetScoreTrend_UsesBucketKeyForEachGranularity()
    {
        var (userId, subjectId, topicId) = await SeedCurriculumAsync();
        var jan1 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        await AddAttemptAsync(userId, subjectId, topicId, score: 7, timeSpentSeconds: 600, jan1);

        var expectedKeys = new Dictionary<string, string>
        {
            ["day"] = "2026-01-01",
            ["week"] = "W01-2026",
            ["month"] = "2026-01"
        };

        foreach (var (granularity, expectedKey) in expectedKeys)
        {
            var buckets = await _repo.GetScoreTrendAsync(
                userId, null, null, jan1.AddDays(-7), jan1.AddDays(7), granularity, "practice", "all", CancellationToken.None);

            buckets.Should().Contain(b => b.Period == expectedKey, $"granularity '{granularity}' should bucket 2026-01-01 as {expectedKey}");
        }
    }

    private async Task<int> SeedUserAsync()
    {
        var user = new User($"metrics-{Guid.NewGuid():N}@example.com", "hash");
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user.Id;
    }

    private async Task<(int UserId, int SubjectId, int TopicId)> SeedCurriculumAsync()
    {
        var userId = await SeedUserAsync();
        var (subjectId, topicIds) = await SeedSubjectWithTopicsAsync("Mechanics");
        return (userId, subjectId, topicIds[0]);
    }

    private async Task<(int SubjectId, int[] TopicIds)> SeedSubjectWithTopicsAsync(params string[] topicNames)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var subject = new Subject("Physics", $"PHY{suffix}", 1);
        _db.Subjects.Add(subject);
        await _db.SaveChangesAsync();

        var topics = topicNames
            .Select((name, index) => new Topic(subject.Id, name, index + 1))
            .ToList();
        _db.Topics.AddRange(topics);
        await _db.SaveChangesAsync();

        return (subject.Id, topics.Select(t => t.Id).ToArray());
    }

    private async Task AddAttemptAsync(int userId, int subjectId, int topicId, int score, int timeSpentSeconds, DateTime completedAt)
    {
        var attempt = new Attempt(userId, subjectId, topicId, totalQuestions: 10, timeLimitMinutes: 10);
        attempt.Complete(score, timeSpentSeconds);
        EntityTestHelpers.SetPrivateProperty(attempt, nameof(Attempt.CompletedAt), completedAt);

        _db.Attempts.Add(attempt);
        await _db.SaveChangesAsync();
    }

    private async Task AddMasteryAsync(int userId, int topicId, params int[] scores)
    {
        var mastery = new TopicMastery(userId, topicId);
        foreach (var score in scores) mastery.UpdateMastery(score);

        _db.TopicMasteries.Add(mastery);
        await _db.SaveChangesAsync();
    }
}
