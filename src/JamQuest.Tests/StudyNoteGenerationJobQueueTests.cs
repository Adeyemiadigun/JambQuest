using FluentAssertions;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Services;

namespace JamQuest.Tests;

/// <summary>
/// Dedupe/active-job behaviour of <see cref="StudyNoteGenerationJobQueue"/>
/// via its pure <c>FindActiveJob</c> seam — no database required, so these run
/// without Docker. Enqueue (spec section 5.3): at most one queued/running shared job
/// per topic, and one per student+topic for personal jobs; concurrent requests
/// return the existing active job instead of creating a duplicate.
/// </summary>
public sealed class StudyNoteGenerationJobQueueTests
{
    private const int Topic42 = 42;
    private const int Topic43 = 43;
    private const int AdminUser = 1;
    private const int StudentUser = 9;
    private const int OtherStudentUser = 10;

    private static readonly DateTime T0 = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void FindActiveJob_Shared_ReturnsExistingActiveRegardlessOfRequester()
    {
        var active = SharedJob(requestedBy: AdminUser, enqueuedAtUtc: T0);

        var found = StudyNoteGenerationJobQueue.FindActiveJob(
            [active], GenerationKind.Shared, Topic42, requestedByUserId: 999);

        found.Should().BeSameAs(active);
    }

    [Fact]
    public void FindActiveJob_Personal_ReturnsExistingActiveForSameStudentOnly()
    {
        var active = PersonalJob(requestedBy: StudentUser, enqueuedAtUtc: T0);

        StudyNoteGenerationJobQueue.FindActiveJob(
                [active], GenerationKind.Personal, Topic42, StudentUser)
            .Should().BeSameAs(active);

        StudyNoteGenerationJobQueue.FindActiveJob(
                [active], GenerationKind.Personal, Topic42, OtherStudentUser)
            .Should().BeNull();
    }

    [Fact]
    public void FindActiveJob_IgnoresTerminalJobsAndOtherKindsOrTopics()
    {
        var completed = SharedJob(AdminUser, T0);
        completed.MarkCompleted(finalScore: 90, attemptCount: 1, T0.AddMinutes(2));
        var failed = SharedJob(AdminUser, T0.AddMinutes(1));
        failed.MarkFailed("AI generation failed. Please try again later.", 1, T0.AddMinutes(3));
        var cancelled = PersonalJob(StudentUser, T0);
        cancelled.MarkCancelled("Host shutting down.", T0.AddMinutes(1));
        var otherTopic = SharedJob(AdminUser, T0, topicId: Topic43);

        var found = StudyNoteGenerationJobQueue.FindActiveJob(
            [completed, failed, cancelled, otherTopic], GenerationKind.Shared, Topic42, AdminUser);

        found.Should().BeNull();
    }

    [Fact]
    public void FindActiveJob_ReturnsEarliestActiveJob()
    {
        var later = PersonalJob(StudentUser, T0.AddMinutes(5));
        later.MarkRunning(T0.AddMinutes(6));
        var earlier = PersonalJob(StudentUser, T0);

        var found = StudyNoteGenerationJobQueue.FindActiveJob(
            [later, earlier], GenerationKind.Personal, Topic42, StudentUser);

        found.Should().BeSameAs(earlier);
    }

    [Fact]
    public void ToStatus_MapsJobFields()
    {
        var job = PersonalJob(StudentUser, T0, studentStudyNoteId: 321);
        job.MarkRunning(T0.AddMinutes(1));

        var status = StudyNoteGenerationJobQueue.ToStatus(job);

        status.JobId.Should().Be(job.Id);
        status.Kind.Should().Be(GenerationKind.Personal);
        status.TopicId.Should().Be(Topic42);
        status.StudentStudyNoteId.Should().Be(321);
        status.RequestedByUserId.Should().Be(StudentUser);
        status.Status.Should().Be(StudyNoteJobStatus.Running);
        status.AttemptCount.Should().Be(0);
        status.FinalScore.Should().BeNull();
        status.Error.Should().BeNull();
        status.EnqueuedAtUtc.Should().Be(T0);
        status.StartedAtUtc.Should().Be(T0.AddMinutes(1));
        status.CompletedAtUtc.Should().BeNull();
    }

    private static StudyNoteGenerationJob SharedJob(int requestedBy, DateTime enqueuedAtUtc, int topicId = Topic42) =>
        new(GenerationKind.Shared, topicId, requestedBy, studentStudyNoteId: null, enqueuedAtUtc);

    private static StudyNoteGenerationJob PersonalJob(int requestedBy, DateTime enqueuedAtUtc, int? studentStudyNoteId = 321) =>
        new(GenerationKind.Personal, Topic42, requestedBy, studentStudyNoteId, enqueuedAtUtc);
}
