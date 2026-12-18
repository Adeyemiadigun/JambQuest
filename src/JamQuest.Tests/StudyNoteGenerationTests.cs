using System.Text.Json;
using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.StudyNotes.Commands;
using JamQuest.Application.Features.StudyNotes.Queries;
using JamQuest.Application.Features.Syllabus.Queries;
using JamQuest.Application.Interfaces;
using JamQuest.Application.Options;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using JamQuest.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace JamQuest.Tests;

/// <summary>
/// Guards the study-note repository reads against a real PostgreSQL instance: the
/// generation-context builder (grounding sample questions plus personal mistake
/// context) and the saved-note/library reads. The builder's LINQ (explanation-first
/// ordering, correct-option projection, error-category grouping) can only be proven
/// to translate by running it against Postgres, so these live behind DockerFact
/// like the other repository integration suites.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class StudyNoteGenerationContextIntegrationTests : IAsyncLifetime
{
    private readonly AppDbContext _db;
    private readonly StudyNoteRepository _repository;

    public StudyNoteGenerationContextIntegrationTests(PostgresFixture fixture)
    {
        _db = fixture.CreateDbContext();
        _repository = new StudyNoteRepository(_db);
    }

    public async Task InitializeAsync() => await _db.Database.MigrateAsync();

    public Task DisposeAsync()
    {
        _db.Dispose();
        return Task.CompletedTask;
    }

    [DockerFact]
    public async Task BuildGenerationContext_ReturnsSampleQuestionsWithCorrectAnswers()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (subject, topic) = await SeedSubjectAndTopicAsync(suffix);

        var prerequisite = new Topic(subject.Id, $"Vectors {suffix}", 2);
        _db.Topics.Add(prerequisite);
        await _db.SaveChangesAsync();
        _db.TopicPrerequisites.Add(new TopicPrerequisite(topic.Id, prerequisite.Id, strength: 5));
        await _db.SaveChangesAsync();

        // First question (lowest Id) deliberately has no explanation: with a sample
        // cap of 3 the explained questions must win, in Id order.
        var questions = new List<Question>();
        for (var i = 1; i <= 5; i++)
        {
            questions.Add(new Question(
                topic.Id,
                $"Stem {i} {suffix}",
                i == 1 ? null : $"Explanation {i} {suffix}",
                null,
                "medium",
                2024,
                "JAMB",
                $"SN-{suffix}-{i}",
                hasDiagram: i == 2,
                diagramDescription: i == 2 ? $"Diagram {suffix}" : null,
                [new QuestionOption("A", $"Correct {i} {suffix}", true), new QuestionOption("B", $"Wrong {i}", false)]));
        }

        _db.Questions.AddRange(questions);
        await _db.SaveChangesAsync();

        var context = await _repository.BuildGenerationContextAsync(topic.Id, userId: null, sampleCount: 3);

        context.Should().NotBeNull();
        context!.TopicId.Should().Be(topic.Id);
        context.SubjectId.Should().Be(subject.Id);
        context.SubjectName.Should().Be(subject.Name);
        context.TopicName.Should().Be(topic.Name);
        context.PrerequisiteNames.Should().BeEquivalentTo([prerequisite.Name]);
        context.Personal.Should().BeNull();

        context.SampleQuestions.Should().HaveCount(3); // sample cap respected
        context.SampleQuestions.Select(q => q.QuestionText)
            .Should().Equal($"Stem 2 {suffix}", $"Stem 3 {suffix}", $"Stem 4 {suffix}");
        context.SampleQuestions.Select(q => q.CorrectAnswerText)
            .Should().Equal($"Correct 2 {suffix}", $"Correct 3 {suffix}", $"Correct 4 {suffix}");
        context.SampleQuestions.Should().OnlyContain(q => q.Explanation != null);
        context.SampleQuestions[0].DiagramDescription.Should().Be($"Diagram {suffix}");
    }

    [DockerFact]
    public async Task BuildGenerationContext_PersonalVariant_ReturnsMasteryAttemptsErrorCategoriesAndMissedStems()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (subject, topic) = await SeedSubjectAndTopicAsync(suffix);

        var user = new User($"personal-{suffix}@example.com", "hash");
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var longStem = $"LongStem {suffix} " + new string('a', 400);
        var longQuestion = SeedQuestion(topic.Id, longStem, suffix, 1);
        var secondQuestion = SeedQuestion(topic.Id, $"Short stem 2 {suffix}", suffix, 2);
        var thirdQuestion = SeedQuestion(topic.Id, $"Short stem 3 {suffix}", suffix, 3);
        _db.Questions.AddRange(longQuestion, secondQuestion, thirdQuestion);
        await _db.SaveChangesAsync();

        var mastery = new TopicMastery(user.Id, topic.Id);
        mastery.UpdateMastery(80);
        _db.TopicMasteries.Add(mastery);

        var firstAttempt = SeedCompletedAttemptWithMiss(user.Id, subject.Id, topic.Id, longQuestion);
        var secondAttempt = SeedCompletedAttemptWithMiss(user.Id, subject.Id, topic.Id, secondQuestion);
        var thirdAttempt = SeedCompletedAttemptWithMiss(user.Id, subject.Id, topic.Id, thirdQuestion);
        _db.Attempts.AddRange(firstAttempt, secondAttempt, thirdAttempt);
        await _db.SaveChangesAsync();

        var utcNow = DateTime.UtcNow;
        _db.AttemptAnswerErrorTags.AddRange(
            new AttemptAnswerErrorTag(AnswerId(firstAttempt), user.Id, AnswerErrorCategory.ForgotFormula, utcNow),
            new AttemptAnswerErrorTag(AnswerId(secondAttempt), user.Id, AnswerErrorCategory.ForgotFormula, utcNow),
            new AttemptAnswerErrorTag(AnswerId(thirdAttempt), user.Id, AnswerErrorCategory.MisreadQuestion, utcNow));
        await _db.SaveChangesAsync();

        var context = await _repository.BuildGenerationContextAsync(topic.Id, user.Id, sampleCount: 12);

        context.Should().NotBeNull();
        context!.Personal.Should().NotBeNull();
        context.Personal!.BestScorePercentage.Should().Be(80);
        context.Personal.AttemptsInTopic.Should().Be(3);
        context.Personal.TopErrorCategories.Should().HaveCountLessThanOrEqualTo(3);
        context.Personal.TopErrorCategories.Should().ContainInOrder(
            AnswerErrorCategory.ForgotFormula, AnswerErrorCategory.MisreadQuestion);
        context.Personal.RecentMissedStems.Should().Contain($"Short stem 2 {suffix}", $"Short stem 3 {suffix}");
        context.Personal.RecentMissedStems.Should().OnlyContain(stem => stem.Length <= 300);
        context.Personal.RecentMissedStems.Should().Contain(stem => stem.Length == 300 && stem.StartsWith("LongStem"));
    }

    [DockerFact]
    public async Task BuildGenerationContext_ReturnsNullForMissingTopic()
    {
        var context = await _repository.BuildGenerationContextAsync(987_654, userId: null, sampleCount: 12);

        context.Should().BeNull();
    }

    [DockerFact]
    public async Task GetPublishedByTopicId_ReturnsOnlyPublishedNote()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (_, topic) = await SeedSubjectAndTopicAsync(suffix);
        var draftTopic = new Topic(topic.SubjectId, $"Electromagnetism {suffix}", 2);
        _db.Topics.Add(draftTopic);
        await _db.SaveChangesAsync();

        _db.StudyNotes.Add(new StudyNote(topic.Id, "Published title", "Published body", null, null, null, null));
        var draftNote = new StudyNote(draftTopic.Id, "Draft title", "Draft body", null, null, null, null);
        draftNote.MarkDraft();
        _db.StudyNotes.Add(draftNote);
        await _db.SaveChangesAsync();

        var published = await _repository.GetPublishedByTopicIdAsync(topic.Id);
        published.Should().NotBeNull();
        published!.Status.Should().Be(StudyNoteStatus.Published);

        (await _repository.GetPublishedByTopicIdAsync(draftTopic.Id)).Should().BeNull();
        // The any-status lookup is unchanged: it still returns the draft.
        (await _repository.GetByTopicIdAsync(draftTopic.Id)).Should().NotBeNull();
    }

    [DockerFact]
    public async Task GetReviewQueue_ReturnsNeedsReviewAndGradedDraftOnly_UpdatedAtDescending()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (subject, needsReviewTopic) = await SeedSubjectAndTopicAsync(suffix);
        var gradedDraftTopic = new Topic(subject.Id, $"Waves {suffix}", 2);
        var publishedTopic = new Topic(subject.Id, $"Optics {suffix}", 3);
        var ungradedDraftTopic = new Topic(subject.Id, $"Sound {suffix}", 4);
        _db.Topics.AddRange(gradedDraftTopic, publishedTopic, ungradedDraftTopic);
        await _db.SaveChangesAsync();

        var now = DateTime.UtcNow;
        var needsReviewNote = new StudyNote(needsReviewTopic.Id, "Needs review title", "Needs review body", null, null, null, null);
        needsReviewNote.ApplyAiDraft(
            new SharedNoteDraft("Needs review title", "Needs review body", null, null, null, null),
            StudyNoteStatus.NeedsReview, grade: 70, breakdownJson: "{}",
            promptVersion: "study-note-v1", generatorModel: "gen-model", verifierModel: "ver-model",
            searchQuery: null, videosJson: null, utcNow: now.AddHours(-2));
        var gradedDraftNote = new StudyNote(gradedDraftTopic.Id, "Graded draft title", "Graded draft body", null, null, null, null);
        gradedDraftNote.ApplyAiDraft(
            new SharedNoteDraft("Graded draft title", "Graded draft body", null, null, null, null),
            StudyNoteStatus.Draft, grade: 40, breakdownJson: "{}",
            promptVersion: "study-note-v1", generatorModel: "gen-model", verifierModel: "ver-model",
            searchQuery: null, videosJson: null, utcNow: now.AddHours(-1));
        var publishedNote = new StudyNote(publishedTopic.Id, "Published title", "Published body", null, null, null, null);
        var ungradedDraftNote = new StudyNote(ungradedDraftTopic.Id, "Ungraded draft title", "Ungraded draft body", null, null, null, null);
        ungradedDraftNote.MarkDraft();
        _db.StudyNotes.AddRange(needsReviewNote, gradedDraftNote, publishedNote, ungradedDraftNote);
        await _db.SaveChangesAsync();

        var result = await _repository.GetReviewQueueAsync(page: 1, pageSize: 20);

        var seededTopicIds = new[] { needsReviewTopic.Id, gradedDraftTopic.Id, publishedTopic.Id, ungradedDraftTopic.Id };
        result.Items.Select(i => i.TopicId).Should().NotContain(publishedTopic.Id).And.NotContain(ungradedDraftTopic.Id);

        // Only this test's needs_review + graded draft rows, newest UpdatedAt first.
        var queued = result.Items.Where(i => seededTopicIds.Contains(i.TopicId)).ToList();
        queued.Select(i => i.TopicId).Should().Equal(gradedDraftTopic.Id, needsReviewTopic.Id);
        queued[0].Status.Should().Be(StudyNoteStatus.Draft);
        queued[0].AiGrade.Should().Be(40);
        queued[0].TopicName.Should().Be(gradedDraftTopic.Name);
        queued[0].SubjectName.Should().Be(subject.Name);
        queued[1].Status.Should().Be(StudyNoteStatus.NeedsReview);
        queued[1].AiGrade.Should().Be(70);
        queued[1].AiGradeBreakdownJson.Should().Be("{}");
    }

    [DockerFact]
    public async Task SaveIsSavedGetSavedTopicsAndRemoveSave_RoundTripPublishedOnly()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (subject, topic) = await SeedSubjectAndTopicAsync(suffix);
        var draftTopic = new Topic(subject.Id, $"Optics {suffix}", 2);
        _db.Topics.Add(draftTopic);
        await _db.SaveChangesAsync();

        var user = new User($"saver-{suffix}@example.com", "hash");
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        _db.StudyNotes.Add(new StudyNote(topic.Id, "Published title", "Published body", null, null, null, null));
        var draftNote = new StudyNote(draftTopic.Id, "Draft title", "Draft body", null, null, null, null);
        draftNote.MarkDraft();
        _db.StudyNotes.Add(draftNote);
        await _db.SaveChangesAsync();

        (await _repository.IsSavedAsync(user.Id, topic.Id)).Should().BeFalse();

        await _repository.SaveAsync(new StudentSavedStudyNote(user.Id, topic.Id, DateTime.UtcNow));
        await _repository.SaveAsync(new StudentSavedStudyNote(user.Id, draftTopic.Id, DateTime.UtcNow));
        await _db.SaveChangesAsync();

        (await _repository.IsSavedAsync(user.Id, topic.Id)).Should().BeTrue();

        var saved = await _repository.GetSavedTopicsAsync(user.Id);
        saved.Should().ContainSingle();
        saved[0].TopicId.Should().Be(topic.Id);
        saved[0].TopicName.Should().Be(topic.Name);
        saved[0].SubjectName.Should().Be(subject.Name);

        await _repository.RemoveSaveAsync(user.Id, topic.Id);
        await _db.SaveChangesAsync();

        (await _repository.IsSavedAsync(user.Id, topic.Id)).Should().BeFalse();
        (await _repository.GetSavedTopicsAsync(user.Id)).Should().BeEmpty();
    }

    private async Task<(Subject Subject, Topic Topic)> SeedSubjectAndTopicAsync(string suffix)
    {
        var subject = new Subject($"Physics {suffix}", $"SN{suffix[..6].ToUpperInvariant()}", 1);
        _db.Subjects.Add(subject);
        await _db.SaveChangesAsync();

        var topic = new Topic(subject.Id, $"Motion {suffix}", 1);
        _db.Topics.Add(topic);
        await _db.SaveChangesAsync();

        return (subject, topic);
    }

    private static Question SeedQuestion(int topicId, string text, string suffix, int index) =>
        new(
            topicId,
            text,
            $"Explanation {index} {suffix}",
            null,
            "medium",
            2024,
            "JAMB",
            $"SNQ-{suffix}-{index}",
            hasDiagram: false,
            diagramDescription: null,
            [new QuestionOption("A", $"Correct {index} {suffix}", true), new QuestionOption("B", $"Wrong {index}", false)]);

    private static Attempt SeedCompletedAttemptWithMiss(int userId, int subjectId, int topicId, Question missedQuestion)
    {
        var attempt = new Attempt(userId, subjectId, topicId, totalQuestions: 10, timeLimitMinutes: 10);
        var wrongOptionId = missedQuestion.Options.Single(o => !o.IsCorrect).Id;
        // IsCorrect stays false: a missed answer.
        attempt.Answers.Add(new AttemptAnswer(missedQuestion.Id, wrongOptionId, timeTakenSeconds: 30));
        attempt.Complete(score: 7, timeSpentSeconds: 60);
        return attempt;
    }

    private static int AnswerId(Attempt attempt) => attempt.Answers.Single().Id;
}

/// <summary>
/// Pipeline tests for <see cref="ProcessStudyNoteGenerationJobCommand"/>: generation,
/// YouTube search (gating/fallback), verification grading, one revision pass and
/// threshold routing for shared and personal notes. All providers and repositories
/// are mocked — no live API calls.
/// </summary>
public sealed class ProcessStudyNoteGenerationJobTests
{
    private const int Topic42 = 42;
    private const string VideoUrlA = "https://www.youtube.com/watch?v=videoA";
    private const string VideoUrlB = "https://www.youtube.com/watch?v=videoB";
    private const string DefaultQuery = "Physics Motion JAMB explained";

    private static readonly VideoCandidate VideoA = new("Lecture A", VideoUrlA, "Channel A", 600);
    private static readonly VideoCandidate VideoB = new("Lecture B", VideoUrlB, "Channel B", 900);

    [Fact]
    public async Task Shared_Score90_PublishesNoteWithGradeAndPrimaryVideo()
    {
        var job = SharedJob();
        var harness = new PipelineHarness(job, SharedCtx());
        var draft = Draft();
        harness.Ai
            .Setup(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(draft);
        harness.Ai
            .Setup(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Grade(90, relevance: new Dictionary<string, int> { [VideoUrlA] = 80, [VideoUrlB] = 40 }));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        result.FinalScore.Should().Be(90);
        result.Attempts.Should().Be(1);
        job.Status.Should().Be(StudyNoteJobStatus.Completed);
        job.AttemptCount.Should().Be(1);

        harness.AddedNote.Should().NotBeNull();
        harness.AddedNote!.Status.Should().Be(StudyNoteStatus.Published);
        harness.AddedNote.AiGrade.Should().Be(90);
        harness.AddedNote.IsAiGenerated.Should().BeTrue();
        harness.AddedNote.VideoUrl.Should().Be(VideoUrlA);
        harness.AddedNote.SuggestedVideosJson.Should().Contain(VideoUrlA).And.Contain("relevanceScore");
        harness.AddedNote.SuggestedVideosJson!.IndexOf(VideoUrlA, StringComparison.Ordinal)
            .Should().BeLessThan(harness.AddedNote.SuggestedVideosJson.IndexOf(VideoUrlB, StringComparison.Ordinal));
        harness.YouTube.Verify(m => m.SearchAsync(DefaultQuery, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Shared_Scores70Then82_PublishesAfterRevisionWithCriticisms()
    {
        var job = SharedJob();
        var harness = new PipelineHarness(job, SharedCtx());
        harness.Ai
            .SetupSequence(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft())
            .ReturnsAsync(Draft());
        harness.Ai
            .SetupSequence(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Grade(70, criticisms: ["Fix the worked example step"]))
            .ReturnsAsync(Grade(82, criticisms: ["Worked example still skips the unit conversion"],
                relevance: new Dictionary<string, int> { [VideoUrlA] = 88 }));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        result.FinalScore.Should().Be(82);
        result.Attempts.Should().Be(2);
        harness.AddedNote.Should().NotBeNull();
        harness.AddedNote!.Status.Should().Be(StudyNoteStatus.Published);
        harness.AddedNote.AiGrade.Should().Be(82);
        // Persisted breakdown carries the FINAL grade's criticisms (not attempt 1's),
        // alongside the dimension scores, in the {scores, criticisms} shape.
        AssertBreakdown(harness.AddedNote.AiGradeBreakdownJson, 82,
            ["Worked example still skips the unit conversion"]);
        harness.Ai.Verify(
            m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(),
                It.Is<IReadOnlyList<string>?>(c => c != null && c.Contains("Fix the worked example step")),
                It.IsAny<CancellationToken>()),
            Times.Once);
        // Same search query on revision: videos from attempt 1 are reused.
        harness.YouTube.Verify(m => m.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Shared_Scores70And70_NeedsReviewWithGradePersisted()
    {
        var job = SharedJob();
        var harness = new PipelineHarness(job, SharedCtx());
        SetupGenerateAndGrades(harness, Grade(70, criticisms: ["Still unclear"]),
            Grade(70, criticisms: ["Final wording is still unclear", "Diagram label is missing"]));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        result.FinalScore.Should().Be(70);
        result.Attempts.Should().Be(2);
        harness.AddedNote.Should().NotBeNull();
        harness.AddedNote!.Status.Should().Be(StudyNoteStatus.NeedsReview);
        harness.AddedNote.AiGrade.Should().Be(70);
        // Needs-review routing is driven by the final grade, whose criticisms persist.
        AssertBreakdown(harness.AddedNote.AiGradeBreakdownJson, 70,
            ["Final wording is still unclear", "Diagram label is missing"]);
        harness.AddedNote.PublishedAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task Shared_Scores40And40_RemainsDraft()
    {
        var job = SharedJob();
        var harness = new PipelineHarness(job, SharedCtx());
        SetupGenerateAndGrades(harness, Grade(40, criticisms: ["Wrong formula"]), Grade(40, criticisms: ["Wrong formula"]));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        result.FinalScore.Should().Be(40);
        harness.AddedNote.Should().NotBeNull();
        harness.AddedNote!.Status.Should().Be(StudyNoteStatus.Draft);
        harness.AddedNote.AiGrade.Should().Be(40);
    }

    [Fact]
    public async Task Personal_Score65_IsReadyBelowSharedPass()
    {
        var personalNote = PersonalNote();
        var job = PersonalJob(personalNote.Id);
        var harness = new PipelineHarness(job, PersonalCtx(), personalNote: personalNote);
        harness.Ai
            .Setup(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft());
        harness.Ai
            .Setup(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Grade(65, criticisms: ["Could add a diagram reference"],
                relevance: new Dictionary<string, int> { [VideoUrlA] = 70 }));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        result.FinalScore.Should().Be(65);
        result.Attempts.Should().Be(1);
        personalNote.Status.Should().Be(StudentStudyNoteStatus.Ready);
        personalNote.AiGrade.Should().Be(65);
        // Personal ready routing persists the final grade's criticisms too.
        AssertBreakdown(personalNote.AiGradeBreakdownJson, 65, ["Could add a diagram reference"]);
        personalNote.VideoUrl.Should().Be(VideoUrlA);
        harness.AddedNote.Should().BeNull();
    }

    [Fact]
    public async Task Personal_PassesNoteRequestFocusToBuildGenerationContext()
    {
        var personalNote = PersonalNote("focus on SI units and conversions");
        var job = PersonalJob(personalNote.Id);
        var harness = new PipelineHarness(job, PersonalCtx(), personalNote: personalNote);
        harness.Ai
            .Setup(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Grade(65, relevance: new Dictionary<string, int> { [VideoUrlA] = 70 }));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        harness.StudyNotes.Verify(
            m => m.BuildGenerationContextAsync(Topic42, 9, 12, "focus on SI units and conversions", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Shared_PassesNullFocusToBuildGenerationContext()
    {
        var job = SharedJob();
        var harness = new PipelineHarness(job, SharedCtx());
        harness.Ai
            .Setup(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Grade(90));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        harness.StudyNotes.Verify(
            m => m.BuildGenerationContextAsync(Topic42, null, 12, null, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Shared_OverlongCriticisms_AreTruncatedFromEndToFitBreakdownColumn()
    {
        var job = SharedJob();
        var harness = new PipelineHarness(job, SharedCtx());
        harness.Ai
            .Setup(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft());
        harness.Ai
            .Setup(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Grade(90, criticisms: ["kept short criticism", new string('x', 3000), "dropped tail"]));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        harness.AddedNote.Should().NotBeNull();
        harness.AddedNote!.AiGradeBreakdownJson.Should().NotBeNull();
        harness.AddedNote.AiGradeBreakdownJson!.Length.Should().BeLessThanOrEqualTo(2000);
        // Valid JSON with scores intact; overlong criticisms dropped from the end.
        AssertBreakdown(harness.AddedNote.AiGradeBreakdownJson, 90, ["kept short criticism"]);
    }

    [Fact]
    public async Task Personal_Scores50And50_NoteFailsButJobCompletesWithScore()
    {
        var personalNote = PersonalNote();
        var job = PersonalJob(personalNote.Id);
        var harness = new PipelineHarness(job, PersonalCtx(), personalNote: personalNote);
        SetupGenerateAndGrades(harness, Grade(50, criticisms: ["Too vague"]), Grade(50, criticisms: ["Too vague"]));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        result.FinalScore.Should().Be(50);
        result.Attempts.Should().Be(2);
        job.Status.Should().Be(StudyNoteJobStatus.Completed);
        personalNote.Status.Should().Be(StudentStudyNoteStatus.Failed);
        personalNote.ErrorMessage.Should().Contain("score 50/100");
    }

    [Fact]
    public async Task GeneratorThrows_JobAndPersonalNoteFailWithSanitizedMessage()
    {
        var personalNote = PersonalNote();
        var job = PersonalJob(personalNote.Id);
        var harness = new PipelineHarness(job, PersonalCtx(), personalNote: personalNote);
        harness.Ai
            .Setup(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Gemini API key is not configured. Provider detail: secret-response-body"));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Failed);
        job.Status.Should().Be(StudyNoteJobStatus.Failed);
        job.Error.Should().Be("AI generation failed. Please try again later.");
        job.Error.Should().NotContain("secret");
        personalNote.Status.Should().Be(StudentStudyNoteStatus.Failed);
        personalNote.ErrorMessage.Should().Be("AI generation failed. Please try again later.");
        harness.AddedNote.Should().BeNull();
    }

    [Fact]
    public async Task GeneratorThrowsTimeout_JobAndPersonalNoteFailWithAttemptsStamped()
    {
        var personalNote = PersonalNote();
        var job = PersonalJob(personalNote.Id);
        var harness = new PipelineHarness(job, PersonalCtx(), personalNote: personalNote);
        harness.Ai
            .Setup(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("Gemini timed out: secret-response-body"));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Failed);
        result.Attempts.Should().Be(1);
        job.Status.Should().Be(StudyNoteJobStatus.Failed);
        job.AttemptCount.Should().Be(1);
        job.Error.Should().Be("AI generation failed. Please try again later.");
        job.Error.Should().NotContain("secret");
        personalNote.Status.Should().Be(StudentStudyNoteStatus.Failed);
        personalNote.ErrorMessage.Should().Be("AI generation failed. Please try again later.");
        harness.AddedNote.Should().BeNull();
    }

    [Fact]
    public async Task Shared_ManualEditAfterEnqueue_SupersedesDraftAndLeavesNoteUntouched()
    {
        var job = new StudyNoteGenerationJob(
            GenerationKind.Shared, Topic42, requestedByUserId: 1, studentStudyNoteId: null,
            DateTime.UtcNow.AddMinutes(-10));
        var harness = new PipelineHarness(job, SharedCtx());
        var manualNote = new StudyNote(Topic42, "Motion Basics", "Original body", null, null, null, null);
        manualNote.UpdateContent("Manual edited title", "Manual edited body", "manual concepts", null, null, null, isAiGenerated: false);
        harness.StudyNotes
            .Setup(m => m.GetTrackedByTopicIdAsync(Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(manualNote);
        harness.Ai
            .Setup(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft());
        harness.Ai
            .Setup(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Grade(90));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        result.FinalScore.Should().Be(90);
        result.Attempts.Should().Be(1);
        job.Error.Should().Be("Superseded by a manual edit made after this job was queued.");
        manualNote.Title.Should().Be("Manual edited title");
        manualNote.Content.Should().Be("Manual edited body");
        manualNote.Status.Should().Be(StudyNoteStatus.Published);
        manualNote.IsAiGenerated.Should().BeFalse();
        manualNote.AiGrade.Should().BeNull();
        harness.AddedNote.Should().BeNull();
    }

    [Fact]
    public async Task YouTubeThrows_StillPublishesWithSearchQueryFallback()
    {
        var job = SharedJob();
        var harness = new PipelineHarness(job, SharedCtx());
        harness.YouTube
            .Setup(m => m.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("YouTube quota exceeded: secret-response-body"));
        harness.Ai
            .Setup(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft());
        harness.Ai
            .Setup(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Grade(90));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        harness.AddedNote.Should().NotBeNull();
        harness.AddedNote!.Status.Should().Be(StudyNoteStatus.Published);
        harness.AddedNote.VideoUrl.Should().BeNullOrEmpty();
        harness.AddedNote.SuggestedSearchQuery.Should().Be(DefaultQuery);
    }

    [Fact]
    public async Task JobAlreadyRunning_IsNoOp()
    {
        var job = SharedJob();
        job.MarkRunning(DateTime.UtcNow);
        var harness = new PipelineHarness(job, SharedCtx());

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Running);
        harness.Ai.Verify(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.YouTube.Verify(m => m.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task YouTubeGate_DailyCapReached_SkipsSearchButStillPublishes()
    {
        var job = SharedJob();
        var harness = new PipelineHarness(job, SharedCtx(), jobsCreatedToday: 100);
        harness.Ai
            .Setup(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft());
        harness.Ai
            .Setup(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Grade(90));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Completed);
        harness.YouTube.Verify(m => m.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.AddedNote.Should().NotBeNull();
        harness.AddedNote!.VideoUrl.Should().BeNullOrEmpty();
        harness.AddedNote.SuggestedSearchQuery.Should().Be(DefaultQuery);
    }

    [Fact]
    public async Task NotConfigured_FeatureDisabled_FailsFastWithoutGeneration()
    {
        var personalNote = PersonalNote();
        var job = PersonalJob(personalNote.Id);
        var options = DefaultOptions();
        options.Enabled = false;
        var harness = new PipelineHarness(job, PersonalCtx(), personalNote: personalNote, options: options);

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Failed);
        job.Status.Should().Be(StudyNoteJobStatus.Failed);
        job.Error.Should().Be("AI generation failed. Please try again later.");
        personalNote.Status.Should().Be(StudentStudyNoteStatus.Failed);
        personalNote.ErrorMessage.Should().Be("AI generation failed. Please try again later.");
        harness.Ai.Verify(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.Ai.Verify(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.YouTube.Verify(m => m.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.AddedNote.Should().BeNull();
    }

    [Fact]
    public async Task NotConfigured_MissingApiKey_FailsFastWithoutGeneration()
    {
        var job = SharedJob();
        var options = DefaultOptions();
        options.GeminiApiKey = null;
        var harness = new PipelineHarness(job, SharedCtx(), options: options);

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Failed);
        job.Error.Should().Be("AI generation failed. Please try again later.");
        harness.Ai.Verify(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.YouTube.Verify(m => m.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.AddedNote.Should().BeNull();
    }

    [Fact]
    public void IsConfigured_GeminiKeyFromEnvironment_CountsAsConfiguredWhenEnabled()
    {
        // Lives in this class (sequential within the class) so briefly setting the
        // process-wide env var cannot race NotConfigured_MissingApiKey above.
        var previous = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", "env-gemini-key");
            var options = DefaultOptions();
            options.GeminiApiKey = null;

            options.IsConfigured.Should().BeTrue();

            options.Enabled = false;
            options.IsConfigured.Should().BeFalse();
        }
        finally
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", previous);
        }
    }

    [Fact]
    public async Task OverlongDraft_JobFailsAndNothingIsPublished()
    {
        var job = SharedJob();
        var harness = new PipelineHarness(job, SharedCtx());
        harness.Ai
            .Setup(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(content: new string('a', 10_001)));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Failed);
        job.Error.Should().Be("AI generation failed. Please try again later.");
        harness.AddedNote.Should().BeNull();
    }

    [Fact]
    public async Task TopicNotFound_JobAndPersonalNoteFail()
    {
        var personalNote = PersonalNote();
        var job = PersonalJob(personalNote.Id);
        var harness = new PipelineHarness(job, context: null, personalNote: personalNote);

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalStatus.Should().Be(StudyNoteJobStatus.Failed);
        job.Error.Should().Be("Topic not found.");
        personalNote.Status.Should().Be(StudentStudyNoteStatus.Failed);
        harness.Ai.Verify(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RevisionWithChangedQuery_SearchesAgain()
    {
        var job = SharedJob();
        var harness = new PipelineHarness(job, SharedCtx());
        harness.Ai
            .SetupSequence(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft(query: "Physics Motion first query"))
            .ReturnsAsync(Draft(query: "Physics Motion second query"));
        harness.Ai
            .SetupSequence(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Grade(70, criticisms: ["Improve clarity"]))
            .ReturnsAsync(Grade(85, relevance: new Dictionary<string, int> { [VideoUrlA] = 75 }));

        var result = await harness.Handler.Handle(new ProcessStudyNoteGenerationJobCommand(job.Id), CancellationToken.None);

        result.FinalScore.Should().Be(85);
        harness.YouTube.Verify(m => m.SearchAsync("Physics Motion first query", It.IsAny<CancellationToken>()), Times.Once);
        harness.YouTube.Verify(m => m.SearchAsync("Physics Motion second query", It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Parse a persisted <c>{"scores":{...},"criticisms":[...]}</c> breakdown.</summary>
    private static void AssertBreakdown(string? breakdownJson, int expectedAccuracyScore, string[] expectedCriticisms)
    {
        breakdownJson.Should().NotBeNull();
        using var doc = JsonDocument.Parse(breakdownJson!);
        doc.RootElement.GetProperty("scores").GetProperty("accuracy").GetInt32()
            .Should().Be(expectedAccuracyScore);
        doc.RootElement.GetProperty("criticisms").EnumerateArray()
            .Select(c => c.GetString()).Should().Equal(expectedCriticisms);
    }

    private static void SetupGenerateAndGrades(PipelineHarness harness, StudyNoteGrade first, StudyNoteGrade second)
    {
        harness.Ai
            .SetupSequence(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Draft())
            .ReturnsAsync(Draft());
        harness.Ai
            .SetupSequence(m => m.GradeAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<GeneratedStudyNote>(), It.IsAny<IReadOnlyList<VideoCandidate>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(first)
            .ReturnsAsync(second);
    }

    private static StudyNoteGenerationJob SharedJob() =>
        new(GenerationKind.Shared, Topic42, requestedByUserId: 1, studentStudyNoteId: null, DateTime.UtcNow);

    private static StudyNoteGenerationJob PersonalJob(int studentStudyNoteId) =>
        new(GenerationKind.Personal, Topic42, requestedByUserId: 9, studentStudyNoteId, DateTime.UtcNow);

    private static StudentStudyNote PersonalNote(string? requestFocus = null)
    {
        var note = new StudentStudyNote(userId: 9, Topic42, DateTime.UtcNow, requestFocus);
        EntityTestHelpers.SetId(note, 321);
        return note;
    }

    private static StudyNoteGenerationContext SharedCtx() =>
        new(Topic42, 1, "Physics", "Motion", [], [], null);

    private static StudyNoteGenerationContext PersonalCtx() =>
        new(Topic42, 1, "Physics", "Motion", [], [], new PersonalStudyContext(55, 3, ["unit_errors"], ["A missed stem"]));

    private static GeneratedStudyNote Draft(string query = DefaultQuery, string content = "Motion content body") =>
        new("Motion Basics", content, "key concepts", "v = u + at", "worked example", query, "study-note-v2");

    private static StudyNoteGrade Grade(int score, IReadOnlyList<string>? criticisms = null, IReadOnlyDictionary<string, int>? relevance = null) =>
        new(score, new Dictionary<string, int> { ["accuracy"] = score }, criticisms ?? [], relevance ?? new Dictionary<string, int>());

    private static AiStudyNotesOptions DefaultOptions() => new()
    {
        Enabled = true,
        GeminiApiKey = "test-gemini-key",
        GeneratorModel = "gen-model",
        VerifierModel = "ver-model",
        PassThreshold = 75,
        BorderlineThreshold = 60,
        PersonalDeliveryThreshold = 60,
        MaxYouTubeSearchesPerDay = 100,
        SampleQuestionCount = 12
    };

    private sealed class PipelineHarness
    {
        public PipelineHarness(
            StudyNoteGenerationJob job,
            StudyNoteGenerationContext? context,
            StudentStudyNote? personalNote = null,
            AiStudyNotesOptions? options = null,
            int jobsCreatedToday = 0)
        {
            Jobs = new Mock<IStudyNoteGenerationJobRepository>();
            StudyNotes = new Mock<IStudyNoteRepository>();
            StudentNotes = new Mock<IStudentStudyNoteRepository>();
            Ai = new Mock<IStudyNoteAiService>();
            YouTube = new Mock<IYoutubeSearchService>();
            UnitOfWork = new Mock<IUnitOfWork>();

            Jobs.Setup(m => m.GetTrackedByIdAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);
            Jobs.Setup(m => m.CountCreatedSinceAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(jobsCreatedToday);
            StudyNotes.Setup(m => m.BuildGenerationContextAsync(Topic42, It.IsAny<int?>(), 12, It.IsAny<string?>(), It.IsAny<CancellationToken>())).ReturnsAsync(context);
            StudyNotes.Setup(m => m.GetTrackedByTopicIdAsync(Topic42, It.IsAny<CancellationToken>())).ReturnsAsync((StudyNote?)null);
            StudyNotes
                .Setup(m => m.AddAsync(It.IsAny<StudyNote>(), It.IsAny<CancellationToken>()))
                .Callback<StudyNote, CancellationToken>((note, _) => AddedNote = note)
                .Returns(Task.CompletedTask);
            StudentNotes.Setup(m => m.GetTrackedByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(personalNote);
            Ai.Setup(m => m.GenerateAsync(It.IsAny<StudyNoteGenerationContext>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Draft());
            YouTube.Setup(m => m.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<VideoCandidate> { VideoA, VideoB });
            UnitOfWork.Setup(m => m.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            Handler = new ProcessStudyNoteGenerationJobCommandHandler(
                Jobs.Object,
                StudyNotes.Object,
                StudentNotes.Object,
                Ai.Object,
                YouTube.Object,
                options ?? DefaultOptions(),
                UnitOfWork.Object,
                NullLogger<ProcessStudyNoteGenerationJobCommandHandler>.Instance);
        }

        public Mock<IStudyNoteGenerationJobRepository> Jobs { get; }
        public Mock<IStudyNoteRepository> StudyNotes { get; }
        public Mock<IStudentStudyNoteRepository> StudentNotes { get; }
        public Mock<IStudyNoteAiService> Ai { get; }
        public Mock<IYoutubeSearchService> YouTube { get; }
        public Mock<IUnitOfWork> UnitOfWork { get; }
        public ProcessStudyNoteGenerationJobCommandHandler Handler { get; }
        public StudyNote? AddedNote { get; private set; }
    }
}

/// <summary>
/// Task 7 shared-note API handlers: published-only student read, admin generate
/// (configured/cap gating, queue enqueue), review approve/reject, admin any-status
/// read, jobs and review-queue queries, and manual upsert provenance. Repositories
/// and the job queue are mocked — no live provider or database calls.
/// </summary>
public sealed class SharedStudyNoteApiTests
{
    private const int Topic42 = 42;
    private const int AdminUser = 1;

    [Fact]
    public async Task GetStudyNote_NeedsReviewNote_ReturnsNull()
    {
        var repository = new Mock<IStudyNoteRepository>();
        repository
            .Setup(m => m.GetPublishedByTopicIdAsync(Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudyNote?)null);
        repository
            .Setup(m => m.GetByTopicIdAsync(Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NeedsReviewNote());
        var handler = new GetStudyNoteQueryHandler(repository.Object);

        var result = await handler.Handle(new GetStudyNoteQuery(Topic42), CancellationToken.None);

        result.Should().BeNull();
        repository.Verify(m => m.GetPublishedByTopicIdAsync(Topic42, It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(m => m.GetByTopicIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAdminStudyNote_NeedsReviewNote_ReturnsNoteWithGrade()
    {
        var repository = new Mock<IStudyNoteRepository>();
        repository
            .Setup(m => m.GetByTopicIdAsync(Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NeedsReviewNote());
        var handler = new GetAdminStudyNoteQueryHandler(repository.Object);

        var result = await handler.Handle(new GetAdminStudyNoteQuery(Topic42), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Status.Should().Be(StudyNoteStatus.NeedsReview);
        result.AiGrade.Should().Be(70);
        result.AiGradeBreakdownJson.Should().Be("{}");
        result.IsAiGenerated.Should().BeTrue();
    }

    [Fact]
    public async Task GetStudyNote_PublishedNote_ReturnsNoteWithNullBreakdownJson()
    {
        var repository = new Mock<IStudyNoteRepository>();
        repository
            .Setup(m => m.GetPublishedByTopicIdAsync(Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PublishedNote());
        var handler = new GetStudyNoteQueryHandler(repository.Object);

        var result = await handler.Handle(new GetStudyNoteQuery(Topic42), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Status.Should().Be(StudyNoteStatus.Published);
        result.AiGrade.Should().Be(90);
        // M-8: the admin review breakdown is not student-facing payload.
        result.AiGradeBreakdownJson.Should().BeNull();
    }

    [Fact]
    public async Task Generate_NotConfigured_ThrowsAiNotConfiguredAndNeverEnqueues()
    {
        var (handler, queue, _) = GenerateHarness(ConfiguredOptions(enabled: false));

        var act = () => handler.Handle(new GenerateStudyNoteCommand(Topic42, AdminUser), CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("AiNotConfigured");
        queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Generate_MissingTopic_ThrowsEntityNotFoundBeforeCapCheckAndNeverEnqueues()
    {
        var (handler, queue, jobs) = GenerateHarness(ConfiguredOptions(), jobsCreatedToday: 200, topicExists: false);

        var act = () => handler.Handle(new GenerateStudyNoteCommand(Topic42, AdminUser), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
        queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
        jobs.Verify(m => m.CountCreatedSinceAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Generate_DailyCapReached_ThrowsAndNeverEnqueues()
    {
        var options = ConfiguredOptions();
        options.MaxGenerationsPerDay = 5;
        var (handler, queue, _) = GenerateHarness(options, jobsCreatedToday: 5);

        var act = () => handler.Handle(new GenerateStudyNoteCommand(Topic42, AdminUser), CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("GenerationDailyCapReached");
        queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Generate_ConfiguredUnderCap_EnqueuesSharedJobOnce()
    {
        var enqueued = new StudyNoteGenerationJobStatus(
            Guid.NewGuid(), GenerationKind.Shared, Topic42, null, AdminUser,
            StudyNoteJobStatus.Queued, 0, null, null, DateTime.UtcNow, null, null);
        var (handler, queue, jobs) = GenerateHarness(ConfiguredOptions(), jobsCreatedToday: 0, enqueued);

        var result = await handler.Handle(new GenerateStudyNoteCommand(Topic42, AdminUser), CancellationToken.None);

        result.Should().Be(enqueued);
        queue.Verify(
            m => m.EnqueueAsync(GenerationKind.Shared, Topic42, AdminUser, null, It.IsAny<CancellationToken>()),
            Times.Once);
        var todayUtc = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
        jobs.Verify(
            m => m.CountCreatedSinceAsync(todayUtc, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Review_Approve_SetsPublishedWithStampAndCommits()
    {
        var note = NeedsReviewNote();
        var before = DateTime.UtcNow;
        var repository = new Mock<IStudyNoteRepository>();
        repository
            .Setup(m => m.GetTrackedByTopicIdAsync(Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(m => m.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var handler = new ReviewStudyNoteCommandHandler(repository.Object, unitOfWork.Object);

        await handler.Handle(new ReviewStudyNoteCommand(Topic42, "approve"), CancellationToken.None);

        note.Status.Should().Be(StudyNoteStatus.Published);
        note.PublishedAtUtc.Should().NotBeNull();
        (note.PublishedAtUtc!.Value >= before).Should().BeTrue();
        unitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Review_Reject_SetsDraftAndClearsPublishStamp()
    {
        var note = new StudyNote(Topic42, "Manual title", "Manual body", null, null, null, null);
        var repository = new Mock<IStudyNoteRepository>();
        repository
            .Setup(m => m.GetTrackedByTopicIdAsync(Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(m => m.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var handler = new ReviewStudyNoteCommandHandler(repository.Object, unitOfWork.Object);

        await handler.Handle(new ReviewStudyNoteCommand(Topic42, "reject"), CancellationToken.None);

        note.Status.Should().Be(StudyNoteStatus.Draft);
        note.PublishedAtUtc.Should().BeNull();
        unitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Review_MissingNote_ThrowsEntityNotFoundAndNeverCommits()
    {
        var repository = new Mock<IStudyNoteRepository>();
        repository
            .Setup(m => m.GetTrackedByTopicIdAsync(Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudyNote?)null);
        var unitOfWork = new Mock<IUnitOfWork>();
        var handler = new ReviewStudyNoteCommandHandler(repository.Object, unitOfWork.Object);

        var act = () => handler.Handle(new ReviewStudyNoteCommand(Topic42, "approve"), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
        unitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Upsert_ExistingAiNote_PreservesAiProvenanceAndPublishes()
    {
        var note = NeedsReviewNote();
        var repository = new Mock<IStudyNoteRepository>();
        repository
            .Setup(m => m.GetTrackedByTopicIdAsync(Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(m => m.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var handler = new UpsertStudyNoteCommandHandler(repository.Object, unitOfWork.Object);

        var result = await handler.Handle(
            new UpsertStudyNoteCommand(Topic42, "Edited title", "Edited body", null, null, null, null),
            CancellationToken.None);

        note.IsAiGenerated.Should().BeTrue();
        result.IsAiGenerated.Should().BeTrue();
        note.Status.Should().Be(StudyNoteStatus.Published);
        note.PublishedAtUtc.Should().NotBeNull();
        note.Title.Should().Be("Edited title");
        note.AiGrade.Should().Be(70);
        result.AiGradeBreakdownJson.Should().Be("{}");
    }

    [Fact]
    public async Task Upsert_NewNote_RemainsManualAndPublished()
    {
        StudyNote? added = null;
        var repository = new Mock<IStudyNoteRepository>();
        repository
            .Setup(m => m.GetTrackedByTopicIdAsync(Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudyNote?)null);
        repository
            .Setup(m => m.AddAsync(It.IsAny<StudyNote>(), It.IsAny<CancellationToken>()))
            .Callback<StudyNote, CancellationToken>((n, _) => added = n)
            .Returns(Task.CompletedTask);
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(m => m.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var handler = new UpsertStudyNoteCommandHandler(repository.Object, unitOfWork.Object);

        var result = await handler.Handle(
            new UpsertStudyNoteCommand(Topic42, "Manual title", "Manual body", null, null, null, null),
            CancellationToken.None);

        added.Should().NotBeNull();
        added!.IsAiGenerated.Should().BeFalse();
        added.Status.Should().Be(StudyNoteStatus.Published);
        result.IsAiGenerated.Should().BeFalse();
    }

    [Fact]
    public async Task GetStudyNoteJobs_PassesTopicAndStatusThroughAndMapsJobs()
    {
        var job = new StudyNoteGenerationJob(
            GenerationKind.Shared, Topic42, AdminUser, null,
            new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc));
        var jobs = new Mock<IStudyNoteGenerationJobRepository>();
        // Exact uppercase status + clamped paging: the handler must pass the status
        // filter through unchanged (GetRecentAsync matches case-insensitively).
        jobs.Setup(m => m.GetRecentAsync(Topic42, "QUEUED", 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<StudyNoteGenerationJob>([job], 1, 100, 1, 1));
        var handler = new GetStudyNoteJobsQueryHandler(jobs.Object);

        var result = await handler.Handle(
            new GetStudyNoteJobsQuery(Topic42, "QUEUED", Page: 0, PageSize: 500),
            CancellationToken.None);

        result.Items.Should().ContainSingle();
        result.Items[0].JobId.Should().Be(job.Id);
        result.Items[0].Kind.Should().Be(GenerationKind.Shared);
        result.Items[0].TopicId.Should().Be(Topic42);
        result.Items[0].RequestedByUserId.Should().Be(AdminUser);
        result.Items[0].Status.Should().Be(StudyNoteJobStatus.Queued);
        result.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task GetStudyNoteReviewQueue_ClampsPagingAndReturnsRepoPage()
    {
        var item = new StudyNoteReviewItemDto(
            Topic42, "Motion", "Physics", StudyNoteStatus.NeedsReview, 70, "{}", "[]", "Motion Basics");
        var repository = new Mock<IStudyNoteRepository>();
        repository.Setup(m => m.GetReviewQueueAsync(1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<StudyNoteReviewItemDto>([item], 1, 100, 1, 1));
        var handler = new GetStudyNoteReviewQueueQueryHandler(repository.Object);

        var result = await handler.Handle(
            new GetStudyNoteReviewQueueQuery(Page: 0, PageSize: 500),
            CancellationToken.None);

        result.Items.Should().ContainSingle().Which.Should().Be(item);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(100);
    }

    [Fact]
    public void Validators_RejectNonPositiveIdsAndUnknownReviewAction()
    {
        new GenerateStudyNoteCommandValidator()
            .Validate(new GenerateStudyNoteCommand(0, AdminUser)).IsValid.Should().BeFalse();
        new GenerateStudyNoteCommandValidator()
            .Validate(new GenerateStudyNoteCommand(Topic42, 0)).IsValid.Should().BeFalse();
        new GenerateStudyNoteCommandValidator()
            .Validate(new GenerateStudyNoteCommand(Topic42, AdminUser)).IsValid.Should().BeTrue();

        new ReviewStudyNoteCommandValidator()
            .Validate(new ReviewStudyNoteCommand(Topic42, "publish")).IsValid.Should().BeFalse();
        new ReviewStudyNoteCommandValidator()
            .Validate(new ReviewStudyNoteCommand(Topic42, "APPROVE")).IsValid.Should().BeTrue();
        new ReviewStudyNoteCommandValidator()
            .Validate(new ReviewStudyNoteCommand(0, "reject")).IsValid.Should().BeFalse();
    }

    private static StudyNote PublishedNote()
    {
        var note = new StudyNote(Topic42, "Motion Basics", "Manual body", null, null, null, null);
        note.ApplyAiDraft(
            new SharedNoteDraft("Motion Basics", "AI body", "key concepts", "v = u + at", "worked example", null),
            StudyNoteStatus.Published,
            grade: 90,
            breakdownJson: """{"scores":{"accuracy":90},"criticisms":[]}""",
            promptVersion: "study-note-v1",
            generatorModel: "gen-model",
            verifierModel: "ver-model",
            searchQuery: "Physics Motion JAMB explained",
            videosJson: "[]",
            utcNow: DateTime.UtcNow);
        return note;
    }

    private static StudyNote NeedsReviewNote()
    {
        var note = new StudyNote(Topic42, "Motion Basics", "Manual body", null, null, null, null);
        note.ApplyAiDraft(
            new SharedNoteDraft("Motion Basics", "AI body", "key concepts", "v = u + at", "worked example", null),
            StudyNoteStatus.NeedsReview,
            grade: 70,
            breakdownJson: "{}",
            promptVersion: "study-note-v1",
            generatorModel: "gen-model",
            verifierModel: "ver-model",
            searchQuery: "Physics Motion JAMB explained",
            videosJson: "[]",
            utcNow: DateTime.UtcNow);
        return note;
    }

    private static AiStudyNotesOptions ConfiguredOptions(bool enabled = true) => new()
    {
        Enabled = enabled,
        GeminiApiKey = "test-gemini-key",
        GeneratorModel = "gen-model",
        VerifierModel = "ver-model",
        PassThreshold = 75,
        BorderlineThreshold = 60,
        PersonalDeliveryThreshold = 60,
        MaxGenerationsPerDay = 200,
        SampleQuestionCount = 12
    };

    private static (GenerateStudyNoteCommandHandler Handler, Mock<IStudyNoteGenerationJobQueue> Queue, Mock<IStudyNoteGenerationJobRepository> Jobs) GenerateHarness(
        AiStudyNotesOptions options,
        int jobsCreatedToday = 0,
        StudyNoteGenerationJobStatus? enqueued = null,
        bool topicExists = true)
    {
        var queue = new Mock<IStudyNoteGenerationJobQueue>();
        var jobs = new Mock<IStudyNoteGenerationJobRepository>();
        var topics = new Mock<ITopicPrerequisiteRepository>();
        topics.Setup(m => m.TopicExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(topicExists);
        jobs.Setup(m => m.CountCreatedSinceAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(jobsCreatedToday);
        queue.Setup(m => m.EnqueueAsync(GenerationKind.Shared, Topic42, AdminUser, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enqueued ?? new StudyNoteGenerationJobStatus(
                Guid.NewGuid(), GenerationKind.Shared, Topic42, null, AdminUser,
                StudyNoteJobStatus.Queued, 0, null, null, DateTime.UtcNow, null, null));

        var handler = new GenerateStudyNoteCommandHandler(queue.Object, jobs.Object, topics.Object, options);
        return (handler, queue, jobs);
    }
}

/// <summary>
/// Task 8 personal-note APIs: request-personal (configured gate, processing
/// idempotency, ready cooldown, per-student/global caps, create+enqueue),
/// mine list/detail (owner scoping, null for another student's note), save/
/// unsave idempotency and library composition. Also pins the Task 6 I1
/// reconciliation: a personal note stuck in <c>processing</c> whose generation
/// job ended terminally on a worker path (failed/cancelled/completed without
/// a ready note), or which has been processing over 30 minutes with no active
/// job, is marked failed with the generic user-safe message before any
/// cooldown/return logic. Repositories and the job queue are mocked — no live
/// provider or database calls.
/// </summary>
public sealed class PersonalStudyNoteApiTests
{
    private const int Topic42 = 42;
    private const int StudentUser = 9;
    private const int OtherUser = 10;
    private const int NoteId = 321;
    private const int CreatedNoteId = 777;
    private const int MissingTopicId = 999;
    private const string GenericError = "AI generation failed. Please try again later.";

    [Fact]
    public async Task RequestPersonal_NotConfigured_ThrowsAiNotConfiguredBeforeAnyLookup()
    {
        var harness = new PersonalApiHarness();
        harness.Options.Enabled = false;
        var note = ProcessingNote();
        harness.StudentNotes
            .Setup(m => m.GetLatestForTopicAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var act = () => harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("AiNotConfigured");
        harness.StudentNotes.Verify(
            m => m.GetLatestForTopicAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        harness.Queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
        harness.StudentNotes.Verify(
            m => m.AddAsync(It.IsAny<StudentStudyNote>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RequestPersonal_MissingTopic_ThrowsEntityNotFoundBeforeAnyInsert()
    {
        var harness = new PersonalApiHarness();
        harness.Topics
            .Setup(m => m.TopicExistsAsync(MissingTopicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = () => harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, MissingTopicId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
        harness.StudentNotes.Verify(
            m => m.GetLatestForTopicAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        harness.StudentNotes.Verify(
            m => m.AddAsync(It.IsAny<StudentStudyNote>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.Queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RequestPersonal_ProcessingWithActiveJob_ReturnsItIdempotently()
    {
        var harness = new PersonalApiHarness();
        var note = ProcessingNote();
        SetupLatest(harness, note);
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(NoteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobFor(note, StudyNoteJobStatus.Running));

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        result.Id.Should().Be(NoteId);
        result.Status.Should().Be(StudentStudyNoteStatus.Processing);
        result.UserId.Should().Be(StudentUser);
        harness.StudentNotes.Verify(
            m => m.AddAsync(It.IsAny<StudentStudyNote>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.Queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        note.Status.Should().Be(StudentStudyNoteStatus.Processing);
    }

    [Theory]
    [InlineData(StudyNoteJobStatus.Failed)]
    [InlineData(StudyNoteJobStatus.Cancelled)]
    [InlineData(StudyNoteJobStatus.Completed)]
    public async Task RequestPersonal_ProcessingWithTerminalJob_ReconcilesToFailedThenCreatesNew(string terminalStatus)
    {
        var harness = new PersonalApiHarness();
        var note = ProcessingNote();
        SetupLatest(harness, note);
        SetupTracked(harness, note);
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(NoteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobFor(note, terminalStatus));

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        // The orphan is marked failed (tracked entity + commit) before the
        // return/cooldown logic, so this same request goes on to create a
        // fresh note instead of cementing the stuck processing state.
        note.Status.Should().Be(StudentStudyNoteStatus.Failed);
        note.ErrorMessage.Should().Be(GenericError);
        result.Id.Should().Be(CreatedNoteId);
        result.Status.Should().Be(StudentStudyNoteStatus.Processing);
        harness.AddedNote.Should().NotBeNull();
        harness.Queue.Verify(
            m => m.EnqueueAsync(GenerationKind.Personal, Topic42, StudentUser, CreatedNoteId, It.IsAny<CancellationToken>()),
            Times.Once);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task RequestPersonal_ProcessingOver30MinutesWithNoJob_ReconcilesToFailedThenCreatesNew()
    {
        var harness = new PersonalApiHarness();
        var note = ProcessingNote(createdAtUtc: DateTime.UtcNow.AddMinutes(-31));
        SetupLatest(harness, note);
        SetupTracked(harness, note);
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(NoteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudyNoteGenerationJob?)null);

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        note.Status.Should().Be(StudentStudyNoteStatus.Failed);
        note.ErrorMessage.Should().Be(GenericError);
        result.Id.Should().Be(CreatedNoteId);
        harness.Queue.Verify(
            m => m.EnqueueAsync(GenerationKind.Personal, Topic42, StudentUser, CreatedNoteId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RequestPersonal_RecentProcessingWithNoJobYet_ReturnsItWithoutReconciling()
    {
        var harness = new PersonalApiHarness();
        var note = ProcessingNote(createdAtUtc: DateTime.UtcNow.AddMinutes(-5));
        SetupLatest(harness, note);
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(NoteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudyNoteGenerationJob?)null);

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        result.Id.Should().Be(NoteId);
        result.Status.Should().Be(StudentStudyNoteStatus.Processing);
        note.Status.Should().Be(StudentStudyNoteStatus.Processing);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        harness.Queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RequestPersonal_OldProcessingWithActiveQueuedJob_IsNotReconciled()
    {
        var harness = new PersonalApiHarness();
        var note = ProcessingNote(createdAtUtc: DateTime.UtcNow.AddMinutes(-31));
        SetupLatest(harness, note);
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(NoteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobFor(note, StudyNoteJobStatus.Queued));

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        // The 30-minute rule applies only with no active job.
        result.Status.Should().Be(StudentStudyNoteStatus.Processing);
        note.Status.Should().Be(StudentStudyNoteStatus.Processing);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RequestPersonal_ReadyWithinCooldown_ReturnsItBeforeCapsAndNeverEnqueues()
    {
        var harness = new PersonalApiHarness();
        var note = ReadyNote(createdAtUtc: DateTime.UtcNow.AddHours(-2), completedAtUtc: DateTime.UtcNow.AddHours(-1));
        SetupLatest(harness, note);

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        result.Id.Should().Be(NoteId);
        result.Status.Should().Be(StudentStudyNoteStatus.Ready);
        // No video candidates were produced: SuggestedVideosJson stays null
        // (Task 5 contract) and is passed through, never invented as "[]".
        result.SuggestedVideosJson.Should().BeNull();
        result.SuggestedSearchQuery.Should().Be("Physics Motion JAMB explained");
        harness.StudentNotes.Verify(
            m => m.CountCreatedSinceAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
        harness.Jobs.Verify(
            m => m.CountCreatedSinceAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
        harness.StudentNotes.Verify(
            m => m.AddAsync(It.IsAny<StudentStudyNote>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.Queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RequestPersonal_ReadyAfterCooldown_CreatesAndEnqueuesPersonalWithCreatedNoteId()
    {
        var harness = new PersonalApiHarness();
        var note = ReadyNote(createdAtUtc: DateTime.UtcNow.AddHours(-26), completedAtUtc: DateTime.UtcNow.AddHours(-25));
        SetupLatest(harness, note);

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        result.Id.Should().Be(CreatedNoteId);
        result.Status.Should().Be(StudentStudyNoteStatus.Processing);
        result.UserId.Should().Be(StudentUser);
        result.TopicId.Should().Be(Topic42);
        harness.AddedNote.Should().NotBeNull();
        harness.AddedNote!.UserId.Should().Be(StudentUser);
        harness.AddedNote.TopicId.Should().Be(Topic42);
        harness.Queue.Verify(
            m => m.EnqueueAsync(GenerationKind.Personal, Topic42, StudentUser, CreatedNoteId, It.IsAny<CancellationToken>()),
            Times.Once);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RequestPersonal_NoLatestUnderCaps_CreatesAndEnqueues()
    {
        var harness = new PersonalApiHarness();
        harness.StudentNotes
            .Setup(m => m.GetLatestForTopicAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentStudyNote?)null);

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        result.Id.Should().Be(CreatedNoteId);
        result.Status.Should().Be(StudentStudyNoteStatus.Processing);
        harness.Queue.Verify(
            m => m.EnqueueAsync(GenerationKind.Personal, Topic42, StudentUser, CreatedNoteId, It.IsAny<CancellationToken>()),
            Times.Once);
        var todayUtc = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
        harness.StudentNotes.Verify(
            m => m.CountCreatedSinceAsync(StudentUser, todayUtc, It.IsAny<CancellationToken>()),
            Times.Once);
        harness.Jobs.Verify(
            m => m.CountCreatedSinceAsync(todayUtc, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RequestPersonal_WithFocus_StoresTrimmedFocusOnCreatedNote()
    {
        var harness = new PersonalApiHarness();
        harness.StudentNotes
            .Setup(m => m.GetLatestForTopicAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentStudyNote?)null);

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42, "  focus on unit conversions  "), CancellationToken.None);

        result.Id.Should().Be(CreatedNoteId);
        result.RequestFocus.Should().Be("focus on unit conversions");
        harness.AddedNote.Should().NotBeNull();
        harness.AddedNote!.RequestFocus.Should().Be("focus on unit conversions");
        harness.Queue.Verify(
            m => m.EnqueueAsync(GenerationKind.Personal, Topic42, StudentUser, CreatedNoteId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RequestPersonal_WithWhitespaceFocus_StoresNullFocus()
    {
        var harness = new PersonalApiHarness();
        harness.StudentNotes
            .Setup(m => m.GetLatestForTopicAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentStudyNote?)null);

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42, "   "), CancellationToken.None);

        result.RequestFocus.Should().BeNull();
        harness.AddedNote.Should().NotBeNull();
        harness.AddedNote!.RequestFocus.Should().BeNull();
    }

    [Fact]
    public async Task RequestPersonal_ProcessingIdempotent_WithNewFocus_ReturnsExistingNoteUnchanged()
    {
        var harness = new PersonalApiHarness();
        var note = ProcessingNote(requestFocus: "original focus on graphs");
        SetupLatest(harness, note);
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(NoteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobFor(note, StudyNoteJobStatus.Running));

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42, "replacement focus"), CancellationToken.None);

        result.Id.Should().Be(NoteId);
        result.RequestFocus.Should().Be("original focus on graphs");
        note.RequestFocus.Should().Be("original focus on graphs");
        harness.StudentNotes.Verify(
            m => m.AddAsync(It.IsAny<StudentStudyNote>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.Queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RequestPersonal_ReadyWithinCooldown_WithNewFocus_ReturnsExistingNoteUnchanged()
    {
        var harness = new PersonalApiHarness();
        var note = ReadyNote(
            createdAtUtc: DateTime.UtcNow.AddHours(-2),
            completedAtUtc: DateTime.UtcNow.AddHours(-1),
            requestFocus: "original focus on graphs");
        SetupLatest(harness, note);

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42, "replacement focus"), CancellationToken.None);

        result.Id.Should().Be(NoteId);
        result.Status.Should().Be(StudentStudyNoteStatus.Ready);
        result.RequestFocus.Should().Be("original focus on graphs");
        note.RequestFocus.Should().Be("original focus on graphs");
        harness.StudentNotes.Verify(
            m => m.AddAsync(It.IsAny<StudentStudyNote>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.Queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public void StudentStudyNote_OverlongRequestFocus_ThrowsArgumentException()
    {
        Action act = () => _ = new StudentStudyNote(StudentUser, Topic42, DateTime.UtcNow, new string('x', 501));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void RequestPersonalValidator_RejectsFocusLongerThan500()
    {
        var validator = new RequestPersonalStudyNoteCommandValidator();

        validator.Validate(new RequestPersonalStudyNoteCommand(StudentUser, Topic42, null)).IsValid.Should().BeTrue();
        validator.Validate(new RequestPersonalStudyNoteCommand(StudentUser, Topic42, new string('x', 500))).IsValid.Should().BeTrue();
        validator.Validate(new RequestPersonalStudyNoteCommand(StudentUser, Topic42, new string('x', 501))).IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task RequestPersonal_QueueDedupesToDifferentNote_FailsDuplicateAndReturnsExistingNote()
    {
        var harness = new PersonalApiHarness();
        var existing = ProcessingNote();
        harness.StudentNotes
            .Setup(m => m.GetLatestForTopicAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentStudyNote?)null);
        harness.StudentNotes
            .Setup(m => m.GetByIdAsync(NoteId, StudentUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        harness.Queue
            .Setup(m => m.EnqueueAsync(GenerationKind.Personal, Topic42, StudentUser, CreatedNoteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StudyNoteGenerationJobStatus(
                Guid.NewGuid(), GenerationKind.Personal, Topic42, NoteId, StudentUser,
                StudyNoteJobStatus.Queued, 0, null, null, DateTime.UtcNow, null, null));

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        harness.AddedNote.Should().NotBeNull();
        harness.AddedNote!.Status.Should().Be(StudentStudyNoteStatus.Failed);
        harness.AddedNote.ErrorMessage.Should().Be(GenericError);
        result.Id.Should().Be(NoteId);
        result.Status.Should().Be(StudentStudyNoteStatus.Processing);
        result.UserId.Should().Be(StudentUser);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task RequestPersonal_FailedLatest_CreatesNew()
    {
        var harness = new PersonalApiHarness();
        var note = ProcessingNote(createdAtUtc: DateTime.UtcNow.AddHours(-2));
        note.Fail("previous failure", DateTime.UtcNow.AddHours(-1));
        SetupLatest(harness, note);

        var result = await harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        result.Id.Should().Be(CreatedNoteId);
        harness.Queue.Verify(
            m => m.EnqueueAsync(GenerationKind.Personal, Topic42, StudentUser, CreatedNoteId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RequestPersonal_PerStudentDailyCap_ThrowsPersonalNoteCooldownBeforeGlobalCheck()
    {
        var harness = new PersonalApiHarness();
        harness.Options.MaxPersonalGenerationsPerDayPerStudent = 5;
        harness.StudentNotes
            .Setup(m => m.GetLatestForTopicAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentStudyNote?)null);
        harness.StudentNotes
            .Setup(m => m.CountCreatedSinceAsync(StudentUser, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        var act = () => harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("PersonalNoteCooldown");
        harness.Jobs.Verify(
            m => m.CountCreatedSinceAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
        harness.StudentNotes.Verify(
            m => m.AddAsync(It.IsAny<StudentStudyNote>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.Queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RequestPersonal_GlobalDailyCap_ThrowsGenerationDailyCapReached()
    {
        var harness = new PersonalApiHarness();
        harness.Options.MaxGenerationsPerDay = 200;
        harness.StudentNotes
            .Setup(m => m.GetLatestForTopicAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentStudyNote?)null);
        harness.Jobs
            .Setup(m => m.CountCreatedSinceAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(200);

        var act = () => harness.RequestHandler().Handle(
            new RequestPersonalStudyNoteCommand(StudentUser, Topic42), CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("GenerationDailyCapReached");
        harness.StudentNotes.Verify(
            m => m.AddAsync(It.IsAny<StudentStudyNote>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.Queue.Verify(
            m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetMyStudyNote_OtherUsersNote_ReturnsNullWithoutReconciling()
    {
        var harness = new PersonalApiHarness();
        harness.StudentNotes
            .Setup(m => m.GetByIdAsync(NoteId, OtherUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentStudyNote?)null);

        var result = await harness.GetMyStudyNoteHandler().Handle(
            new GetMyStudyNoteQuery(OtherUser, NoteId), CancellationToken.None);

        result.Should().BeNull();
        harness.Jobs.Verify(
            m => m.GetByStudentStudyNoteIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetMyStudyNote_OwnReadyNote_ReturnsDtoWithNullSuggestedVideosPassedThrough()
    {
        var harness = new PersonalApiHarness();
        var note = ReadyNote(createdAtUtc: DateTime.UtcNow.AddHours(-3), completedAtUtc: DateTime.UtcNow.AddHours(-2));
        harness.StudentNotes
            .Setup(m => m.GetByIdAsync(NoteId, StudentUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var result = await harness.GetMyStudyNoteHandler().Handle(
            new GetMyStudyNoteQuery(StudentUser, NoteId), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Status.Should().Be(StudentStudyNoteStatus.Ready);
        result.Title.Should().Be("Motion Basics");
        result.SuggestedVideosJson.Should().BeNull();
        result.AiGrade.Should().Be(80);
        harness.Jobs.Verify(
            m => m.GetByStudentStudyNoteIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(StudyNoteJobStatus.Failed)]
    [InlineData(StudyNoteJobStatus.Cancelled)]
    [InlineData(StudyNoteJobStatus.Completed)]
    public async Task GetMyStudyNote_ProcessingWithTerminalJob_ReconcilesToFailedAndReturnsIt(string terminalStatus)
    {
        var harness = new PersonalApiHarness();
        var note = ProcessingNote();
        SetupOwned(harness, note);
        SetupTracked(harness, note);
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(NoteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobFor(note, terminalStatus));

        var result = await harness.GetMyStudyNoteHandler().Handle(
            new GetMyStudyNoteQuery(StudentUser, NoteId), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Status.Should().Be(StudentStudyNoteStatus.Failed);
        result.ErrorMessage.Should().Be(GenericError);
        note.Status.Should().Be(StudentStudyNoteStatus.Failed);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetMyStudyNote_ProcessingOver30MinutesWithNoJob_ReconcilesToFailed()
    {
        var harness = new PersonalApiHarness();
        var note = ProcessingNote(createdAtUtc: DateTime.UtcNow.AddMinutes(-31));
        SetupOwned(harness, note);
        SetupTracked(harness, note);
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(NoteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudyNoteGenerationJob?)null);

        var result = await harness.GetMyStudyNoteHandler().Handle(
            new GetMyStudyNoteQuery(StudentUser, NoteId), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Status.Should().Be(StudentStudyNoteStatus.Failed);
        result.ErrorMessage.Should().Be(GenericError);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetMyStudyNote_ProcessingWithActiveRunningJob_ReturnsProcessingWithoutCommit()
    {
        var harness = new PersonalApiHarness();
        var note = ProcessingNote(createdAtUtc: DateTime.UtcNow.AddMinutes(-31));
        SetupOwned(harness, note);
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(NoteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobFor(note, StudyNoteJobStatus.Running));

        var result = await harness.GetMyStudyNoteHandler().Handle(
            new GetMyStudyNoteQuery(StudentUser, NoteId), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Status.Should().Be(StudentStudyNoteStatus.Processing);
        note.Status.Should().Be(StudentStudyNoteStatus.Processing);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetMyStudyNotes_ReconcilesOnlyOrphanProcessingItemsAndPreservesPaging()
    {
        var harness = new PersonalApiHarness();
        var orphan = ProcessingNote(id: 321);
        var active = ProcessingNote(id: 322);
        var ready = ReadyNote(id: 323, createdAtUtc: DateTime.UtcNow.AddHours(-4), completedAtUtc: DateTime.UtcNow.AddHours(-3));
        SetupTracked(harness, orphan);
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(321, It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobFor(orphan, StudyNoteJobStatus.Failed));
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(322, It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobFor(active, StudyNoteJobStatus.Running));
        harness.StudentNotes
            .Setup(m => m.GetMineAsync(StudentUser, 2, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<StudentStudyNote>([orphan, active, ready], 2, 20, 23, 2));

        var result = await harness.GetMyStudyNotesHandler().Handle(
            new GetMyStudyNotesQuery(StudentUser, Page: 2, PageSize: 20), CancellationToken.None);

        result.Items.Should().HaveCount(3);
        result.Items[0].Status.Should().Be(StudentStudyNoteStatus.Failed);
        result.Items[0].ErrorMessage.Should().Be(GenericError);
        result.Items[1].Status.Should().Be(StudentStudyNoteStatus.Processing);
        result.Items[2].Status.Should().Be(StudentStudyNoteStatus.Ready);
        result.Items[2].SuggestedVideosJson.Should().BeNull();
        result.Page.Should().Be(2);
        result.PageSize.Should().Be(20);
        result.TotalCount.Should().Be(23);
        result.TotalPages.Should().Be(2);
        orphan.Status.Should().Be(StudentStudyNoteStatus.Failed);
        active.Status.Should().Be(StudentStudyNoteStatus.Processing);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetMyStudyNotes_ClampsPaging()
    {
        var harness = new PersonalApiHarness();
        harness.StudentNotes
            .Setup(m => m.GetMineAsync(StudentUser, 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<StudentStudyNote>([], 1, 100, 0, 0));

        var result = await harness.GetMyStudyNotesHandler().Handle(
            new GetMyStudyNotesQuery(StudentUser, Page: 0, PageSize: 500), CancellationToken.None);

        result.Items.Should().BeEmpty();
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(100);
        harness.StudentNotes.Verify(
            m => m.GetMineAsync(StudentUser, 1, 100, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Save_WhenNotSaved_AddsSaveAndCommits()
    {
        var harness = new PersonalApiHarness();
        harness.StudyNotes
            .Setup(m => m.IsSavedAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await harness.SaveHandler().Handle(
            new SaveStudyNoteCommand(StudentUser, Topic42, Saved: true), CancellationToken.None);

        harness.AddedSave.Should().NotBeNull();
        harness.AddedSave!.UserId.Should().Be(StudentUser);
        harness.AddedSave.TopicId.Should().Be(Topic42);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Save_WhenAlreadySaved_IsIdempotentWithoutAddingOrCommitting()
    {
        var harness = new PersonalApiHarness();
        harness.StudyNotes
            .Setup(m => m.IsSavedAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await harness.SaveHandler().Handle(
            new SaveStudyNoteCommand(StudentUser, Topic42, Saved: true), CancellationToken.None);

        harness.AddedSave.Should().BeNull();
        harness.StudyNotes.Verify(
            m => m.SaveAsync(It.IsAny<StudentSavedStudyNote>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Unsave_WhenSaved_RemovesSaveAndCommits()
    {
        var harness = new PersonalApiHarness();
        harness.StudyNotes
            .Setup(m => m.RemoveSaveAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await harness.SaveHandler().Handle(
            new SaveStudyNoteCommand(StudentUser, Topic42, Saved: false), CancellationToken.None);

        harness.StudyNotes.Verify(
            m => m.RemoveSaveAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()), Times.Once);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Unsave_WhenNotSaved_IsIdempotentAndDoesNotThrow()
    {
        var harness = new PersonalApiHarness();
        harness.StudyNotes
            .Setup(m => m.RemoveSaveAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await harness.SaveHandler().Handle(
            new SaveStudyNoteCommand(StudentUser, Topic42, Saved: false), CancellationToken.None);

        harness.StudyNotes.Verify(
            m => m.SaveAsync(It.IsAny<StudentSavedStudyNote>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Save_MissingTopic_ThrowsEntityNotFoundBeforeAnyInsert()
    {
        var harness = new PersonalApiHarness();
        harness.Topics
            .Setup(m => m.TopicExistsAsync(MissingTopicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = () => harness.SaveHandler().Handle(
            new SaveStudyNoteCommand(StudentUser, MissingTopicId, Saved: true), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
        harness.StudyNotes.Verify(
            m => m.IsSavedAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        harness.StudyNotes.Verify(
            m => m.SaveAsync(It.IsAny<StudentSavedStudyNote>(), It.IsAny<CancellationToken>()), Times.Never);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetLibrary_ComposesPersonalAndSavedNewestFirstAndExcludesSavedUnpublished()
    {
        var harness = new PersonalApiHarness();
        var personalUpdated = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var savedUpdated = personalUpdated.AddHours(1);

        var subject = new Subject("Physics", "PHY", 1);
        EntityTestHelpers.SetId(subject, 1);
        var topic = new Topic(1, "Motion", 1);
        EntityTestHelpers.SetId(topic, Topic42);
        EntityTestHelpers.SetPrivateProperty(topic, nameof(Topic.Subject), subject);
        var personal = ReadyNote(id: NoteId, createdAtUtc: personalUpdated.AddHours(-1), completedAtUtc: personalUpdated, requestFocus: "focus on graph slopes");
        EntityTestHelpers.SetPrivateProperty(personal, nameof(StudentStudyNote.Topic), topic);

        harness.StudentNotes
            .Setup(m => m.GetMineAsync(StudentUser, 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<StudentStudyNote>([personal], 1, 100, 1, 1));
        harness.StudyNotes
            .Setup(m => m.GetSavedTopicsAsync(StudentUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<(int TopicId, string TopicName, string SubjectName)>
            {
                (43, "Optics", "Physics"),
                (44, "Waves", "Physics")
            });
        var savedNote = new StudyNote(43, "Optics Basics", "Optics body", null, null, null, null);
        savedNote.ApplyAiDraft(
            new SharedNoteDraft("Optics Basics", "AI optics body", null, null, null, null),
            StudyNoteStatus.Published,
            grade: 90,
            breakdownJson: "{}",
            promptVersion: "study-note-v1",
            generatorModel: "gen-model",
            verifierModel: "ver-model",
            searchQuery: "Physics Optics JAMB explained",
            videosJson: null,
            utcNow: savedUpdated);
        harness.StudyNotes
            .Setup(m => m.GetPublishedByTopicIdAsync(43, It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedNote);
        // Topic 44 was saved before its note was published (or a published note
        // has since left published): the library only surfaces it once published.
        harness.StudyNotes
            .Setup(m => m.GetPublishedByTopicIdAsync(44, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudyNote?)null);

        var result = await harness.LibraryHandler().Handle(
            new GetStudyNoteLibraryQuery(StudentUser), CancellationToken.None);

        result.Should().HaveCount(2);
        result[0].Kind.Should().Be("saved");
        result[0].TopicId.Should().Be(43);
        result[0].TopicName.Should().Be("Optics");
        result[0].SubjectName.Should().Be("Physics");
        result[0].NoteId.Should().BeNull();
        result[0].Title.Should().Be("Optics Basics");
        result[0].Status.Should().Be(StudyNoteStatus.Published);
        result[0].UpdatedAtUtc.Should().Be(savedUpdated);
        result[0].RequestFocus.Should().BeNull();

        result[1].Kind.Should().Be("personal");
        result[1].TopicId.Should().Be(Topic42);
        result[1].TopicName.Should().Be("Motion");
        result[1].SubjectName.Should().Be("Physics");
        result[1].NoteId.Should().Be(NoteId);
        result[1].Title.Should().Be("Motion Basics");
        result[1].Status.Should().Be(StudentStudyNoteStatus.Ready);
        result[1].UpdatedAtUtc.Should().Be(personalUpdated);
        result[1].RequestFocus.Should().Be("focus on graph slopes");
    }

    [Fact]
    public async Task GetLibrary_ProcessingWithTerminalJob_ReconcilesToFailedAndReturnsFailed()
    {
        var harness = new PersonalApiHarness();
        var orphan = ProcessingNote();
        SetupTracked(harness, orphan);
        harness.Jobs
            .Setup(m => m.GetByStudentStudyNoteIdAsync(NoteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobFor(orphan, StudyNoteJobStatus.Failed));
        harness.StudentNotes
            .Setup(m => m.GetMineAsync(StudentUser, 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<StudentStudyNote>([orphan], 1, 100, 1, 1));
        harness.StudyNotes
            .Setup(m => m.GetSavedTopicsAsync(StudentUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<(int TopicId, string TopicName, string SubjectName)>());

        var result = await harness.LibraryHandler().Handle(
            new GetStudyNoteLibraryQuery(StudentUser), CancellationToken.None);

        result.Should().HaveCount(1);
        result[0].Kind.Should().Be("personal");
        result[0].NoteId.Should().Be(NoteId);
        result[0].Status.Should().Be(StudentStudyNoteStatus.Failed);
        // RevisionLibraryItemDto carries no error text; the generic user-safe
        // message lands on the reconciled (tracked) note entity instead.
        orphan.Status.Should().Be(StudentStudyNoteStatus.Failed);
        orphan.ErrorMessage.Should().Be(GenericError);
        harness.UnitOfWork.Verify(m => m.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void Validators_RejectNonPositiveIds()
    {
        new RequestPersonalStudyNoteCommandValidator()
            .Validate(new RequestPersonalStudyNoteCommand(0, Topic42)).IsValid.Should().BeFalse();
        new RequestPersonalStudyNoteCommandValidator()
            .Validate(new RequestPersonalStudyNoteCommand(StudentUser, 0)).IsValid.Should().BeFalse();
        new RequestPersonalStudyNoteCommandValidator()
            .Validate(new RequestPersonalStudyNoteCommand(StudentUser, Topic42)).IsValid.Should().BeTrue();

        new SaveStudyNoteCommandValidator()
            .Validate(new SaveStudyNoteCommand(0, Topic42, true)).IsValid.Should().BeFalse();
        new SaveStudyNoteCommandValidator()
            .Validate(new SaveStudyNoteCommand(StudentUser, 0, false)).IsValid.Should().BeFalse();
        new SaveStudyNoteCommandValidator()
            .Validate(new SaveStudyNoteCommand(StudentUser, Topic42, false)).IsValid.Should().BeTrue();

        new GetMyStudyNotesQueryValidator()
            .Validate(new GetMyStudyNotesQuery(0)).IsValid.Should().BeFalse();
        new GetMyStudyNotesQueryValidator()
            .Validate(new GetMyStudyNotesQuery(StudentUser, Page: 0)).IsValid.Should().BeFalse();
        new GetMyStudyNotesQueryValidator()
            .Validate(new GetMyStudyNotesQuery(StudentUser, PageSize: 101)).IsValid.Should().BeFalse();
        new GetMyStudyNotesQueryValidator()
            .Validate(new GetMyStudyNotesQuery(StudentUser)).IsValid.Should().BeTrue();

        new GetMyStudyNoteQueryValidator()
            .Validate(new GetMyStudyNoteQuery(0, NoteId)).IsValid.Should().BeFalse();
        new GetMyStudyNoteQueryValidator()
            .Validate(new GetMyStudyNoteQuery(StudentUser, 0)).IsValid.Should().BeFalse();
        new GetMyStudyNoteQueryValidator()
            .Validate(new GetMyStudyNoteQuery(StudentUser, NoteId)).IsValid.Should().BeTrue();

        new GetStudyNoteLibraryQueryValidator()
            .Validate(new GetStudyNoteLibraryQuery(0)).IsValid.Should().BeFalse();
        new GetStudyNoteLibraryQueryValidator()
            .Validate(new GetStudyNoteLibraryQuery(StudentUser)).IsValid.Should().BeTrue();
    }

    private static void SetupLatest(PersonalApiHarness harness, StudentStudyNote note) =>
        harness.StudentNotes
            .Setup(m => m.GetLatestForTopicAsync(StudentUser, Topic42, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

    private static void SetupOwned(PersonalApiHarness harness, StudentStudyNote note) =>
        harness.StudentNotes
            .Setup(m => m.GetByIdAsync(NoteId, StudentUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

    private static void SetupTracked(PersonalApiHarness harness, StudentStudyNote note) =>
        harness.StudentNotes
            .Setup(m => m.GetTrackedByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

    private static StudentStudyNote ProcessingNote(int id = NoteId, DateTime? createdAtUtc = null, string? requestFocus = null)
    {
        var note = new StudentStudyNote(StudentUser, Topic42, createdAtUtc ?? DateTime.UtcNow, requestFocus);
        EntityTestHelpers.SetId(note, id);
        return note;
    }

    private static StudentStudyNote ReadyNote(int id = NoteId, DateTime createdAtUtc = default, DateTime completedAtUtc = default, string? requestFocus = null)
    {
        var created = createdAtUtc == default ? DateTime.UtcNow.AddHours(-2) : createdAtUtc;
        var note = ProcessingNote(id, created, requestFocus);
        note.Complete(
            "Motion Basics",
            "Motion content body",
            "key concepts",
            "v = u + at",
            "worked example",
            null,
            suggestedVideosJson: null,
            suggestedSearchQuery: "Physics Motion JAMB explained",
            grade: 80,
            breakdownJson: "{}",
            promptVersion: "study-note-personal-v2",
            generatorModel: "gen-model",
            verifierModel: "ver-model",
            utcNow: completedAtUtc == default ? created : completedAtUtc);
        return note;
    }

    private static StudyNoteGenerationJob JobFor(StudentStudyNote note, string status)
    {
        var job = new StudyNoteGenerationJob(
            GenerationKind.Personal, Topic42, StudentUser, note.Id, DateTime.UtcNow);
        var now = DateTime.UtcNow;
        switch (status)
        {
            case StudyNoteJobStatus.Running:
                job.MarkRunning(now);
                break;
            case StudyNoteJobStatus.Failed:
                job.MarkFailed(GenericError, 1, now);
                break;
            case StudyNoteJobStatus.Cancelled:
                job.MarkCancelled("Host shutting down.", now);
                break;
            case StudyNoteJobStatus.Completed:
                job.MarkCompleted(80, 1, now);
                break;
        }

        return job;
    }

    private sealed class PersonalApiHarness
    {
        public PersonalApiHarness()
        {
            StudentNotes = new Mock<IStudentStudyNoteRepository>();
            Jobs = new Mock<IStudyNoteGenerationJobRepository>();
            Queue = new Mock<IStudyNoteGenerationJobQueue>();
            StudyNotes = new Mock<IStudyNoteRepository>();
            Topics = new Mock<ITopicPrerequisiteRepository>();
            UnitOfWork = new Mock<IUnitOfWork>();
            Options = new AiStudyNotesOptions
            {
                Enabled = true,
                GeminiApiKey = "test-gemini-key",
                GeneratorModel = "gen-model",
                VerifierModel = "ver-model",
                PassThreshold = 75,
                BorderlineThreshold = 60,
                PersonalDeliveryThreshold = 60,
                PersonalCooldownHours = 24,
                MaxPersonalGenerationsPerDayPerStudent = 5,
                MaxGenerationsPerDay = 200,
                SampleQuestionCount = 12
            };

            UnitOfWork.Setup(m => m.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
            Topics
                .Setup(m => m.TopicExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            StudentNotes
                .Setup(m => m.CountCreatedSinceAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);
            Jobs
                .Setup(m => m.CountCreatedSinceAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);
            StudentNotes
                .Setup(m => m.AddAsync(It.IsAny<StudentStudyNote>(), It.IsAny<CancellationToken>()))
                .Callback<StudentStudyNote, CancellationToken>((note, _) =>
                {
                    AddedNote = note;
                    EntityTestHelpers.SetId(note, CreatedNoteId);
                })
                .Returns(Task.CompletedTask);
            Queue
                .Setup(m => m.EnqueueAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StudyNoteGenerationJobStatus(
                    Guid.NewGuid(), GenerationKind.Personal, Topic42, CreatedNoteId, StudentUser,
                    StudyNoteJobStatus.Queued, 0, null, null, DateTime.UtcNow, null, null));
            StudyNotes
                .Setup(m => m.SaveAsync(It.IsAny<StudentSavedStudyNote>(), It.IsAny<CancellationToken>()))
                .Callback<StudentSavedStudyNote, CancellationToken>((save, _) => AddedSave = save)
                .Returns(Task.CompletedTask);
        }

        public Mock<IStudentStudyNoteRepository> StudentNotes { get; }
        public Mock<IStudyNoteGenerationJobRepository> Jobs { get; }
        public Mock<IStudyNoteGenerationJobQueue> Queue { get; }
        public Mock<IStudyNoteRepository> StudyNotes { get; }
        public Mock<ITopicPrerequisiteRepository> Topics { get; }
        public Mock<IUnitOfWork> UnitOfWork { get; }
        public AiStudyNotesOptions Options { get; }
        public StudentStudyNote? AddedNote { get; private set; }
        public StudentSavedStudyNote? AddedSave { get; private set; }

        public RequestPersonalStudyNoteCommandHandler RequestHandler() =>
            new(StudentNotes.Object, Jobs.Object, Queue.Object, Topics.Object, UnitOfWork.Object, Options);

        public GetMyStudyNoteQueryHandler GetMyStudyNoteHandler() =>
            new(StudentNotes.Object, Jobs.Object, UnitOfWork.Object);

        public GetMyStudyNotesQueryHandler GetMyStudyNotesHandler() =>
            new(StudentNotes.Object, Jobs.Object, UnitOfWork.Object);

        public SaveStudyNoteCommandHandler SaveHandler() =>
            new(StudyNotes.Object, Topics.Object, UnitOfWork.Object);

        public GetStudyNoteLibraryQueryHandler LibraryHandler() =>
            new(StudentNotes.Object, StudyNotes.Object, Jobs.Object, UnitOfWork.Object);
    }

    public sealed class SyllabusPublishedNoteBadgeTests
    {
        [Fact]
        public async Task GetSyllabus_FlagsOnlyTopicsWithPublishedStudyNotes()
        {
            var subjectRepository = new Mock<ISubjectRepository>();
            subjectRepository
                .Setup(r => r.GetActiveSyllabusAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    new SubjectDto(1, "Physics", "PHY", 0, 30, [
                        new TopicDto(21, "Projectile Motion", 0, 10),
                        new TopicDto(22, "Waves", 1, 20),
                    ]),
                ]);

            var studyNoteRepository = new Mock<IStudyNoteRepository>();
            studyNoteRepository
                .Setup(r => r.GetPublishedTopicIdsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync([21]);

            var result = await new GetSyllabusQueryHandler(subjectRepository.Object, studyNoteRepository.Object)
                .Handle(new GetSyllabusQuery(), CancellationToken.None);

            result.Should().ContainSingle();
            result[0].Topics.Should().HaveCount(2);
            result[0].Topics.Single(t => t.Id == 21).HasPublishedStudyNote.Should().BeTrue();
            result[0].Topics.Single(t => t.Id == 22).HasPublishedStudyNote.Should().BeFalse();
        }
    }
}
