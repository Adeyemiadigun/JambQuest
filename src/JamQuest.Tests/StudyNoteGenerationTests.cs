using FluentAssertions;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using JamQuest.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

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
