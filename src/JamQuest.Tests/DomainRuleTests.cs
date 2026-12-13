using FluentAssertions;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;

namespace JamQuest.Tests;

public class DomainRuleTests
{
    [Fact]
    public void MistakeBank_FirstMissAndSeparateDayProgress_ResolveAtTwoDays()
    {
        var utc = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var mistake = new MistakeBankEntry(1, 10, 7, utc);

        mistake.Status.Should().Be(MistakeStatus.Active);
        mistake.TimesMissed.Should().Be(1);

        var resolvedBySecondDate = mistake.RecordCorrect(new DateOnly(2026, 12, 1), utc);
        resolvedBySecondDate.Should().BeFalse();
        mistake.ConsecutiveCorrect.Should().Be(1);

        resolvedBySecondDate = mistake.RecordCorrect(new DateOnly(2026, 12, 1), utc.AddMinutes(10));
        resolvedBySecondDate.Should().BeFalse();
        mistake.ConsecutiveCorrect.Should().Be(1);

        resolvedBySecondDate = mistake.RecordCorrect(new DateOnly(2026, 12, 2), utc.AddDays(1));
        resolvedBySecondDate.Should().BeTrue();
        mistake.Status.Should().Be(MistakeStatus.Resolved);
        mistake.ConsecutiveCorrect.Should().Be(2);
        mistake.ResolvedAt.Should().NotBeNull();
    }

    [Fact]
    public void MistakeBank_WrongAnswerResetsAndResolvedMissReopensWithRelapse()
    {
        var utc = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var mistake = new MistakeBankEntry(1, 10, 7, utc);
        mistake.RecordCorrect(new DateOnly(2026, 12, 1), utc);
        mistake.RecordCorrect(new DateOnly(2026, 12, 2), utc.AddDays(1));

        mistake.RecordMiss(utc.AddDays(2));

        mistake.Status.Should().Be(MistakeStatus.Active);
        mistake.RelapseCount.Should().Be(1);
        mistake.ConsecutiveCorrect.Should().Be(0);
        mistake.TimesMissed.Should().Be(2);
    }

    [Fact]
    public void Attempt_AddSelectedQuestions_PreservesDistinctQuestionOrder()
    {
        var attempt = new Attempt(1, 1, null, 2, 30);

        attempt.AddSelectedQuestions([12, 11, 12]);

        attempt.SelectedQuestions.Select(q => q.QuestionId).Should().Equal(12, 11);
        attempt.SelectedQuestions.Select(q => q.OrderIndex).Should().Equal(0, 1);
    }

    [Fact]
    public void Attempt_AddSelectedQuestions_IsRejectedAfterCompletion()
    {
        var attempt = new Attempt(1, 1, null, 1, 30);
        attempt.Complete(1, 60);

        var action = () => attempt.AddSelectedQuestions([11]);

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Question_WithMoreThanOneCorrectOption_IsRejected()
    {
        var options = new List<QuestionOption>
        {
            new("A", "First", true),
            new("B", "Second", true)
        };

        var action = () => new Question(1, "Pick one", null, null, "medium", 2000, "JAMB", "2000:Q1", false, null, options);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("A question must have exactly one correct option.");
    }

    [Fact]
    public void Question_WithFewerThanTwoOptions_IsRejected()
    {
        var options = new List<QuestionOption> { new("A", "Only one", true) };

        var action = () => new Question(1, "Pick one", null, null, "medium", 2000, "JAMB", "2000:Q1", false, null, options);

        action.Should().Throw<ArgumentException>()
            .WithMessage("*at least two options*");
    }

    [Fact]
    public void Question_WithDuplicateOptionLetters_IsRejected()
    {
        var options = new List<QuestionOption>
        {
            new("A", "First", true),
            new("a", "Duplicate", false)
        };

        var action = () => new Question(1, "Pick one", null, null, "medium", 2000, "JAMB", "2000:Q1", false, null, options);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*letters must be unique*");
    }

    [Fact]
    public void Attempt_CannotBeCompletedTwice()
    {
        var attempt = new Attempt(1, 1, 1, 10, 30);
        attempt.Complete(7, 120);

        var action = () => attempt.Complete(8, 130);

        action.Should().Throw<InvalidOperationException>().WithMessage("Attempt is already completed.");
    }

    [Fact]
    public void Attempt_RejectsScoreAboveTotalQuestions()
    {
        var attempt = new Attempt(1, 1, 1, 10, 30);

        var action = () => attempt.Complete(11, 120);

        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Attempt_RejectsNegativeTimeSpent()
    {
        var attempt = new Attempt(1, 1, 1, 10, 30);

        var action = () => attempt.Complete(5, -1);

        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void RefreshToken_RevocationIsIdempotentAndMarksTokenInactive()
    {
        var token = new RefreshToken(1, "hash", DateTime.UtcNow.AddDays(7));

        token.Revoke("replacement");
        var revokedAt = token.RevokedAt;
        token.Revoke("another");

        token.IsRevoked.Should().BeTrue();
        token.IsActive.Should().BeFalse();
        token.RevokedAt.Should().Be(revokedAt);
        token.ReplacedByTokenHash.Should().Be("replacement");
    }

    [Fact]
    public void User_CanBePromotedToAdmin_AndRejectsUnknownRoles()
    {
        var user = new User("student@example.com", "hash");

        user.SetRole("Admin");
        user.Role.Should().Be(UserRoles.Admin);

        var invalid = () => user.SetRole("SuperRoot");
        invalid.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void UserStreak_DayOneActivity_SetsCurrentAndLongestStreakToOne()
    {
        var today = new DateOnly(2026, 11, 29);
        var streak = new UserStreak(1);

        streak.RecordActivity(today);

        streak.CurrentStreak.Should().Be(1);
        streak.LongestStreak.Should().Be(1);
        streak.LastActivityDate.Should().Be(today);
        streak.GetEffectiveCurrentStreak(today).Should().Be(1);
    }

    [Fact]
    public void UserStreak_ConsecutiveDaysIncrement_GapResets_PastDateIgnored_AndStaleReturnsZero()
    {
        var day1 = new DateOnly(2026, 11, 25);
        var day2 = new DateOnly(2026, 11, 26);
        var day5 = new DateOnly(2026, 11, 29);
        var streak = new UserStreak(1);

        streak.RecordActivity(day1);
        streak.RecordActivity(day2);
        streak.RecordActivity(day2); // Same day idempotent
        streak.RecordActivity(day1); // Past date ignored

        streak.CurrentStreak.Should().Be(2);
        streak.LongestStreak.Should().Be(2);
        streak.GetEffectiveCurrentStreak(day5).Should().Be(0); // Stale after 3-day gap

        streak.RecordActivity(day5);
        streak.CurrentStreak.Should().Be(1);
        streak.LongestStreak.Should().Be(2);
    }

    [Fact]
    public void TopicMastery_MastersAtSixtyPercentThreshold()
    {
        var mastery = new TopicMastery(1, 1);

        mastery.UpdateMastery(59);
        mastery.IsMastered.Should().BeFalse();
        mastery.MasteredAt.Should().BeNull();

        mastery.UpdateMastery(60);
        mastery.IsMastered.Should().BeTrue();
        mastery.MasteredAt.Should().NotBeNull();
        mastery.Attempts.Should().Be(2);
    }

    [Fact]
    public void QuestionReport_RejectsUnsupportedReason()
    {
        var action = () => new QuestionReport(1, 1, "arbitrary_reason", null);

        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void StudyNoteWorkflow_Constants_HaveExpectedValues()
    {
        StudyNoteStatus.Draft.Should().Be("draft");
        StudyNoteStatus.Published.Should().Be("published");
        StudyNoteStatus.NeedsReview.Should().Be("needs_review");

        StudentStudyNoteStatus.Processing.Should().Be("processing");
        StudentStudyNoteStatus.Ready.Should().Be("ready");
        StudentStudyNoteStatus.Failed.Should().Be("failed");

        StudyNoteJobStatus.Queued.Should().Be("queued");
        StudyNoteJobStatus.Running.Should().Be("running");
        StudyNoteJobStatus.Completed.Should().Be("completed");
        StudyNoteJobStatus.Failed.Should().Be("failed");
        StudyNoteJobStatus.Cancelled.Should().Be("cancelled");

        GenerationKind.Shared.Should().Be("shared");
        GenerationKind.Personal.Should().Be("personal");
    }

    [Fact]
    public void StudyNote_ManualCtor_DefaultsToPublished()
    {
        var note = new StudyNote(10, "Motion", "Content", null, null, null, null);

        note.Status.Should().Be(StudyNoteStatus.Published);
        note.PublishedAtUtc.Should().Be(note.CreatedAt);
        note.IsAiGenerated.Should().BeFalse();
        note.AiGrade.Should().BeNull();
        note.GeneratedAtUtc.Should().BeNull();
    }

    [Fact]
    public void StudyNote_ApplyAiDraft_NeedsReview_SetsStatusGradeAndAuditFields()
    {
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var note = new StudyNote(10, "Draft", "Old content", null, null, null, null);
        var draft = new SharedNoteDraft("Waves", "New content", "kc", "kf", "we", "https://example.com/v");

        note.ApplyAiDraft(draft, StudyNoteStatus.NeedsReview, 68, "breakdown", "study-note-v1",
            "gen-model", "ver-model", "physics waves jamb", "videos", utc);

        note.Status.Should().Be(StudyNoteStatus.NeedsReview);
        note.AiGrade.Should().Be(68);
        note.AiGradeBreakdownJson.Should().Be("breakdown");
        note.IsAiGenerated.Should().BeTrue();
        note.GeneratedAtUtc.Should().Be(utc);
        note.PublishedAtUtc.Should().BeNull();
        note.Title.Should().Be("Waves");
        note.Content.Should().Be("New content");
        note.KeyConcepts.Should().Be("kc");
        note.VideoUrl.Should().Be("https://example.com/v");
        note.PromptVersion.Should().Be("study-note-v1");
        note.GeneratorModel.Should().Be("gen-model");
        note.VerifierModel.Should().Be("ver-model");
        note.SuggestedSearchQuery.Should().Be("physics waves jamb");
        note.SuggestedVideosJson.Should().Be("videos");
        note.UpdatedAt.Should().Be(utc);
    }

    [Fact]
    public void StudyNote_ApplyAiDraft_Published_SetsPublishedAtUtc()
    {
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var note = new StudyNote(10, "Draft", "Old content", null, null, null, null);
        var draft = new SharedNoteDraft("Waves", "New content", null, null, null, null);

        note.ApplyAiDraft(draft, StudyNoteStatus.Published, 90, null, "study-note-v1",
            "gen-model", "ver-model", null, null, utc);

        note.Status.Should().Be(StudyNoteStatus.Published);
        note.PublishedAtUtc.Should().Be(utc);
    }

    [Fact]
    public void StudyNote_Publish_SetsPublishedAtUtc_MarkNeedsReviewAndMarkDraftClearIt()
    {
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var note = new StudyNote(10, "Draft", "Old content", null, null, null, null);
        var draft = new SharedNoteDraft("Waves", "New content", null, null, null, null);
        note.ApplyAiDraft(draft, StudyNoteStatus.Draft, 40, null, "study-note-v1",
            "gen-model", "ver-model", null, null, utc);

        note.Publish(utc.AddHours(1));

        note.Status.Should().Be(StudyNoteStatus.Published);
        note.PublishedAtUtc.Should().Be(utc.AddHours(1));

        note.MarkNeedsReview();
        note.Status.Should().Be(StudyNoteStatus.NeedsReview);
        note.PublishedAtUtc.Should().BeNull();

        note.MarkDraft();
        note.Status.Should().Be(StudyNoteStatus.Draft);
        note.PublishedAtUtc.Should().BeNull();
    }

    [Fact]
    public void StudyNote_ApplyAiDraft_RejectsNonUtcTimestampInvalidStatusAndGradeOutOfRange()
    {
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var nonUtc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Unspecified);
        var note = new StudyNote(10, "Draft", "Old content", null, null, null, null);
        var draft = new SharedNoteDraft("Waves", "New content", null, null, null, null);

        var nonUtcAction = () => note.ApplyAiDraft(draft, StudyNoteStatus.Draft, 50, null,
            "study-note-v1", "gen-model", "ver-model", null, null, nonUtc);
        nonUtcAction.Should().Throw<ArgumentException>();

        var statusAction = () => note.ApplyAiDraft(draft, "archived", 50, null,
            "study-note-v1", "gen-model", "ver-model", null, null, utc);
        statusAction.Should().Throw<ArgumentException>();

        var gradeAction = () => note.ApplyAiDraft(draft, StudyNoteStatus.Draft, 101, null,
            "study-note-v1", "gen-model", "ver-model", null, null, utc);
        gradeAction.Should().Throw<ArgumentOutOfRangeException>();

        var publishAction = () => note.Publish(nonUtc);
        publishAction.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void StudentStudyNote_StartsProcessing_CompleteSetsReady()
    {
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var note = new StudentStudyNote(7, 10, utc);

        note.Status.Should().Be(StudentStudyNoteStatus.Processing);
        note.CreatedAtUtc.Should().Be(utc);
        note.UpdatedAtUtc.Should().Be(utc);
        note.CompletedAtUtc.Should().BeNull();

        note.Complete("My waves", "Content", "kc", "kf", "we", "https://example.com/v",
            "videos", "physics waves jamb", 81, "breakdown", "study-note-personal-v1",
            "gen-model", "ver-model", utc.AddMinutes(5));

        note.Status.Should().Be(StudentStudyNoteStatus.Ready);
        note.Title.Should().Be("My waves");
        note.Content.Should().Be("Content");
        note.SuggestedVideosJson.Should().Be("videos");
        note.SuggestedSearchQuery.Should().Be("physics waves jamb");
        note.AiGrade.Should().Be(81);
        note.PromptVersion.Should().Be("study-note-personal-v1");
        note.CompletedAtUtc.Should().Be(utc.AddMinutes(5));
        note.UpdatedAtUtc.Should().Be(utc.AddMinutes(5));
        note.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public void StudentStudyNote_FailSetsFailedWithError()
    {
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var note = new StudentStudyNote(7, 10, utc);

        note.Fail("Generation failed, please retry.", utc.AddMinutes(2));

        note.Status.Should().Be(StudentStudyNoteStatus.Failed);
        note.ErrorMessage.Should().Be("Generation failed, please retry.");
        note.CompletedAtUtc.Should().Be(utc.AddMinutes(2));
        note.UpdatedAtUtc.Should().Be(utc.AddMinutes(2));
    }

    [Fact]
    public void StudentStudyNote_RejectsNonUtcTimestampsAndInvalidIds()
    {
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var nonUtc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Unspecified);

        var ctorAction = () => new StudentStudyNote(7, 10, nonUtc);
        ctorAction.Should().Throw<ArgumentException>();

        var idAction = () => new StudentStudyNote(0, 10, utc);
        idAction.Should().Throw<ArgumentOutOfRangeException>();

        var note = new StudentStudyNote(7, 10, utc);
        var completeAction = () => note.Complete("T", "C", null, null, null, null, null, null,
            80, null, "v1", "gen", "ver", nonUtc);
        completeAction.Should().Throw<ArgumentException>();

        var failAction = () => note.Fail("error", nonUtc);
        failAction.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void StudyNoteGenerationJob_QueuedRunningCompleted_StoresScoreAndAttempts()
    {
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var job = new StudyNoteGenerationJob(GenerationKind.Shared, 10, 99, null, utc);

        job.Id.Should().NotBeEmpty();
        job.Kind.Should().Be(GenerationKind.Shared);
        job.TopicId.Should().Be(10);
        job.RequestedByUserId.Should().Be(99);
        job.StudentStudyNoteId.Should().BeNull();
        job.Status.Should().Be(StudyNoteJobStatus.Queued);
        job.AttemptCount.Should().Be(0);
        job.FinalScore.Should().BeNull();
        job.EnqueuedAtUtc.Should().Be(utc);

        job.MarkRunning(utc.AddSeconds(30));

        job.Status.Should().Be(StudyNoteJobStatus.Running);
        job.StartedAtUtc.Should().Be(utc.AddSeconds(30));

        job.MarkCompleted(82, 2, utc.AddMinutes(4));

        job.Status.Should().Be(StudyNoteJobStatus.Completed);
        job.FinalScore.Should().Be(82);
        job.AttemptCount.Should().Be(2);
        job.CompletedAtUtc.Should().Be(utc.AddMinutes(4));
        job.Error.Should().BeNull();
    }

    [Fact]
    public void StudyNoteGenerationJob_MarkFailedAndMarkCancelled_StoreErrorAndStamp()
    {
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var job = new StudyNoteGenerationJob(GenerationKind.Personal, 10, 7, 123, utc);

        job.MarkFailed("Provider unavailable.", 2, utc.AddMinutes(3));

        job.Status.Should().Be(StudyNoteJobStatus.Failed);
        job.AttemptCount.Should().Be(2);
        job.Error.Should().Be("Provider unavailable.");
        job.CompletedAtUtc.Should().Be(utc.AddMinutes(3));

        var cancelled = new StudyNoteGenerationJob(GenerationKind.Personal, 10, 7, 124, utc);
        cancelled.MarkCancelled("Superseded.", utc.AddMinutes(1));

        cancelled.Status.Should().Be(StudyNoteJobStatus.Cancelled);
        cancelled.Error.Should().Be("Superseded.");
        cancelled.CompletedAtUtc.Should().Be(utc.AddMinutes(1));
    }

    [Fact]
    public void StudyNoteGenerationJob_RejectsNonUtcInvalidKindAndInvalidIds()
    {
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var nonUtc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Unspecified);

        var ctorAction = () => new StudyNoteGenerationJob(GenerationKind.Shared, 10, 99, null, nonUtc);
        ctorAction.Should().Throw<ArgumentException>();

        var kindAction = () => new StudyNoteGenerationJob("unknown", 10, 99, null, utc);
        kindAction.Should().Throw<ArgumentException>();

        var idAction = () => new StudyNoteGenerationJob(GenerationKind.Shared, 0, 99, null, utc);
        idAction.Should().Throw<ArgumentOutOfRangeException>();

        var job = new StudyNoteGenerationJob(GenerationKind.Shared, 10, 99, null, utc);
        var runningAction = () => job.MarkRunning(nonUtc);
        runningAction.Should().Throw<ArgumentException>();

        var completedAction = () => job.MarkCompleted(null, 1, nonUtc);
        completedAction.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void StudentSavedStudyNote_CtorSetsUserTopicAndCreatedStamp()
    {
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var nonUtc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Unspecified);

        var saved = new StudentSavedStudyNote(7, 10, utc);

        saved.UserId.Should().Be(7);
        saved.TopicId.Should().Be(10);
        saved.CreatedAtUtc.Should().Be(utc);

        var action = () => new StudentSavedStudyNote(7, 10, nonUtc);
        action.Should().Throw<ArgumentException>();
    }
}
