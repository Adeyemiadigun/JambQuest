using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using JamQuest.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Tests;

/// <summary>
/// Guards the admin student queries against a real PostgreSQL instance. The roster
/// bug these tests exist for was a translation failure that unit tests could not
/// see: sorting after projecting into a record made PostgreSQL reject the query.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class AdminStudentRepositoryIntegrationTests : IAsyncLifetime
{
    private readonly AppDbContext _db;
    private readonly AdminStudentRepository _repository;

    public AdminStudentRepositoryIntegrationTests(PostgresFixture fixture)
    {
        _db = fixture.CreateDbContext();
        _repository = new AdminStudentRepository(
            _db,
            new AttemptRepository(_db),
            new UtmeMockRepository(_db),
            new AttemptErrorTagRepository(_db));
    }

    public async Task InitializeAsync() => await _db.Database.MigrateAsync();

    public Task DisposeAsync()
    {
        _db.Dispose();
        return Task.CompletedTask;
    }

    [DockerFact]
    public async Task GetRoster_TranslatesForEverySortAndDirection()
    {
        foreach (var sort in AdminStudentSort.All)
        {
            foreach (var direction in new[] { "desc", "asc" })
            {
                var page = await _repository.GetRosterAsync(
                    new AdminStudentRosterFilter(Sort: sort, Direction: direction),
                    DateTime.UtcNow);

                page.Items.Should().NotBeNull($"sort '{sort}' / '{direction}' must translate to SQL");
            }
        }
    }

    [DockerFact]
    public async Task GetRoster_TranslatesForEveryStatusFilter()
    {
        foreach (var status in StudentActivityStatus.Filters)
        {
            var page = await _repository.GetRosterAsync(
                new AdminStudentRosterFilter(Status: status),
                DateTime.UtcNow);

            page.Items.Should().NotBeNull($"status '{status}' must translate to SQL");
        }
    }

    [DockerFact]
    public async Task GetRoster_BucketsStudentsByLastSeenAndAttempts()
    {
        var active = await SeedStudentAsync(seenDaysAgo: 1, attempts: 2);
        var idle = await SeedStudentAsync(seenDaysAgo: 12, attempts: 1);
        var dormant = await SeedStudentAsync(seenDaysAgo: 45, attempts: 1);
        var dormantNoHeartbeat = await SeedStudentAsync(seenDaysAgo: null, attempts: 1);
        var neverActive = await SeedStudentAsync(seenDaysAgo: null, attempts: 0);

        var byId = await LoadRosterMapAsync(DateTime.UtcNow);

        byId[active].Status.Should().Be(StudentActivityStatus.Active);
        byId[idle].Status.Should().Be(StudentActivityStatus.Idle);
        byId[dormant].Status.Should().Be(StudentActivityStatus.Dormant);
        byId[dormantNoHeartbeat].Status.Should().Be(StudentActivityStatus.Dormant);
        byId[neverActive].Status.Should().Be(StudentActivityStatus.NeverActive);
    }

    [DockerFact]
    public async Task GetRoster_AggregatesOnlyCompletedAttempts()
    {
        var userId = await SeedStudentAsync(seenDaysAgo: 0, attempts: 3, abandonedAttempts: 2);

        var row = (await LoadRosterMapAsync(DateTime.UtcNow))[userId];

        row.AttemptCount.Should().Be(3);
        row.PracticeCount.Should().Be(3);
        row.MockCount.Should().Be(0);
        row.StudyMinutes.Should().Be(3);
        row.AverageScorePercentage.Should().BeGreaterThan(0);
    }

    [DockerFact]
    public async Task GetRoster_SortsByAttemptsDescending()
    {
        var low = await SeedStudentAsync(seenDaysAgo: 0, attempts: 1);
        var high = await SeedStudentAsync(seenDaysAgo: 0, attempts: 4);

        var page = await _repository.GetRosterAsync(
            new AdminStudentRosterFilter(Sort: AdminStudentSort.Attempts, Direction: "desc", PageSize: 100),
            DateTime.UtcNow);

        var ordered = page.Items.Select(item => item.UserId).ToList();
        ordered.IndexOf(high).Should().BeLessThan(ordered.IndexOf(low));
    }

    [DockerFact]
    public async Task GetRoster_PagesWithStableTotals()
    {
        await SeedStudentAsync(seenDaysAgo: 0, attempts: 1);
        await SeedStudentAsync(seenDaysAgo: 0, attempts: 1);
        await SeedStudentAsync(seenDaysAgo: 0, attempts: 1);

        var page = await _repository.GetRosterAsync(
            new AdminStudentRosterFilter(Page: 1, PageSize: 2),
            DateTime.UtcNow);

        page.Items.Should().HaveCount(2);
        page.TotalCount.Should().BeGreaterThanOrEqualTo(3);
        page.TotalPages.Should().Be((int)Math.Ceiling(page.TotalCount / 2.0));
    }

    [DockerFact]
    public async Task GetEngagement_ZeroFillsTheRequestedWindow()
    {
        await SeedStudentAsync(seenDaysAgo: 0, attempts: 1);

        var engagement = await _repository.GetEngagementAsync(30, DateTime.UtcNow);

        engagement.Days.Should().Be(30);
        engagement.Daily.Should().HaveCount(30);
        engagement.TotalStudents.Should().BeGreaterThan(0);
        engagement.ActiveLast7.Should().BeGreaterThan(0);
        engagement.Daily.Should().OnlyContain(day => day.Date.Length == 10);
    }

    [DockerFact]
    public async Task GetSummary_ReturnsProfileTotalsAndSubjects()
    {
        var (userId, subjectId) = await SeedStudentWithAttemptsAsync(
            seenDaysAgo: 0,
            scores: [7, 9]);

        var summary = await _repository.GetSummaryAsync(
            userId,
            DateTime.UtcNow.Date.AddDays(-30),
            DateTime.UtcNow);

        summary.Should().NotBeNull();
        summary!.Profile.UserId.Should().Be(userId);
        summary.Totals.AttemptCount.Should().Be(2);
        summary.Subjects.Should().Contain(subject => subject.SubjectId == subjectId);
    }

    [DockerFact]
    public async Task GetSummary_ReturnsNullForUnknownStudent()
    {
        var summary = await _repository.GetSummaryAsync(
            987_654,
            DateTime.UtcNow.Date.AddDays(-30),
            DateTime.UtcNow);

        summary.Should().BeNull();
    }

    private async Task<Dictionary<int, AdminStudentRowDto>> LoadRosterMapAsync(DateTime utcNow)
    {
        var page = await _repository.GetRosterAsync(
            new AdminStudentRosterFilter(PageSize: 100, Sort: AdminStudentSort.Joined),
            utcNow);

        return page.Items.ToDictionary(item => item.UserId);
    }

    private async Task<int> SeedStudentAsync(
        int? seenDaysAgo,
        int attempts,
        int abandonedAttempts = 0)
    {
        var (userId, _) = await SeedStudentWithAttemptsAsync(seenDaysAgo, Enumerable.Repeat(7, attempts).ToArray(), abandonedAttempts);
        return userId;
    }

    private async Task<(int UserId, int SubjectId)> SeedStudentWithAttemptsAsync(
        int? seenDaysAgo,
        int[] scores,
        int abandonedAttempts = 0)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var user = new User($"admin-{suffix}@example.com", "hash");

        if (seenDaysAgo is int days)
        {
            user.RecordActivity(DateTime.UtcNow.AddDays(-days));
        }

        _db.Users.Add(user);

        var subject = new Subject("Physics", $"PHY{suffix}", 1);
        _db.Subjects.Add(subject);
        await _db.SaveChangesAsync();

        var topic = new Topic(subject.Id, $"Mechanics {suffix}", 1);
        _db.Topics.Add(topic);
        await _db.SaveChangesAsync();

        foreach (var score in scores)
        {
            var attempt = new Attempt(user.Id, subject.Id, topic.Id, totalQuestions: 10, timeLimitMinutes: 10);
            attempt.Complete(score, timeSpentSeconds: 60);
            _db.Attempts.Add(attempt);
        }

        for (var index = 0; index < abandonedAttempts; index++)
        {
            _db.Attempts.Add(new Attempt(user.Id, subject.Id, topic.Id, totalQuestions: 10, timeLimitMinutes: 10));
        }

        await _db.SaveChangesAsync();
        return (user.Id, subject.Id);
    }
}
