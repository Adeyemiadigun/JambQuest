using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Attempts.Commands;
using JamQuest.Application.Features.Attempts.Validators;
using JamQuest.Application.Features.Mocks.Commands;
using JamQuest.Application.Features.Mocks.Validators;
using JamQuest.Application.Features.TopicPrerequisites.Commands;
using JamQuest.Application.Features.TopicPrerequisites.Validators;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using JamQuest.Domain.Services;
using Moq;

namespace JamQuest.Tests;

public class UtmeMockScoringTests
{
    [Fact]
    public void Project_WeightsEnglish60AndScience40IntoFourHundred()
    {
        var scores = UtmeMockScoring.Project(
        [
            new SubjectPerformance(1, "English", 30, 60),
            new SubjectPerformance(2, "Physics", 20, 40),
            new SubjectPerformance(3, "Chemistry", 20, 40),
            new SubjectPerformance(4, "Biology", 20, 40)
        ]);

        scores.Should().HaveCount(4);
        scores.Select(s => s.Percentage).Should().OnlyContain(p => p == 50);
        scores.Single(s => s.SubjectName == "English").ProjectedContribution.Should().Be(66.7);
        scores.Single(s => s.SubjectName == "Physics").ProjectedContribution.Should().Be(44.4);
        UtmeMockScoring.TotalProjected(scores).Should().Be(200.0);
    }

    [Fact]
    public void Project_EnglishOnlyPerformanceStaysCapped()
    {
        var scores = UtmeMockScoring.Project(
        [
            new SubjectPerformance(1, "English", 60, 60),
            new SubjectPerformance(2, "Physics", 0, 40),
            new SubjectPerformance(3, "Chemistry", 0, 40),
            new SubjectPerformance(4, "Biology", 0, 40)
        ]);

        UtmeMockScoring.TotalProjected(scores).Should().Be(133.3);
    }

    [Fact]
    public void FatigueWindows_UsesFirstAndFinalThirtyMinuteElapsedWindows()
    {
        var answers = new (int ElapsedSeconds, bool IsCorrect)[]
        {
            (300, true),
            (900, false),
            (3600, true),
            (5400, true),
            (6000, false),
            (7100, false)
        };

        var (first, last) = UtmeMockScoring.FatigueWindows(answers, 120);

        first.Should().Be(50);
        last.Should().BeApproximately(33.3, 0.01);
    }

    [Fact]
    public void FatigueWindows_ExcludesEmptyWindows()
    {
        var (first, last) = UtmeMockScoring.FatigueWindows([], 120);

        first.Should().BeNull();
        last.Should().BeNull();
    }
}

public class UtmeMockSummaryTests
{
    private static DateTime UtcNow => new(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(280, 280, "on_track", 0)]
    [InlineData(270, 280, "at_risk", 10)]
    [InlineData(260, 280, "at_risk", 20)]
    [InlineData(259.9, 280, "below_target", 20.1)]
    public void Complete_ClassifiesCutoffBands(
        double projected,
        int cutoff,
        string expectedStatus,
        double expectedGap)
    {
        var summary = new UtmeMockSummary(1, 1, cutoff);

        summary.Complete(projected, null, null, 0, "[]", UtcNow);

        summary.CutoffStatus.Should().Be(expectedStatus);
        summary.GapToCutoff.Should().Be(expectedGap);
    }

    [Fact]
    public void Complete_WithoutTargetCutoffReportsNotSet()
    {
        var summary = new UtmeMockSummary(1, 1, null);

        summary.Complete(250, null, null, 0, "[]", UtcNow);

        summary.CutoffStatus.Should().Be("not_set");
        summary.GapToCutoff.Should().Be(0);
        summary.ProjectedScore.Should().Be(250);
    }

    [Theory]
    [InlineData(100, 96, "none", 4)]
    [InlineData(100, 92, "mild", 8)]
    [InlineData(100, 85, "moderate", 15)]
    [InlineData(100, 80, "moderate", 20)]
    [InlineData(100, 70, "severe", 30)]
    public void Complete_ClassifiesFatigueByAccuracyDrop(
        double first,
        double last,
        string expectedLevel,
        double expectedDrop)
    {
        var summary = new UtmeMockSummary(1, 1, null);

        summary.Complete(200, first, last, 90, "[]", UtcNow);

        summary.FatigueLevel.Should().Be(expectedLevel);
        summary.AccuracyDrop.Should().Be(expectedDrop);
    }

    [Fact]
    public void Complete_WithoutTimedAnswersReportsNoFatigue()
    {
        var summary = new UtmeMockSummary(1, 1, null);

        summary.Complete(200, null, null, 0, "[]", UtcNow);

        summary.FatigueLevel.Should().Be("none");
        summary.AccuracyDrop.Should().BeNull();
        summary.First30Accuracy.Should().BeNull();
    }

    [Fact]
    public void Complete_RequiresUtcTimestamp()
    {
        var summary = new UtmeMockSummary(1, 1, null);

        var act = () => summary.Complete(200, null, null, 0, "[]", new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Local));

        act.Should().Throw<ArgumentException>();
    }
}

public class StartUtmeMockCommandTests
{
    [Fact]
    public async Task Handle_Builds180QuestionMockWithEnglish60AndScience40()
    {
        var subjects = BuildSubjects();
        var questions = BuildQuestions(180, 1000, 10);
        var (handler, attemptRepository, mockRepository, unitOfWork) =
            BuildHandler(subjects, questions);

        var response = await handler.Handle(
            new StartUtmeMockCommand(1, [1, 2, 3, 4], 280, 120, null),
            CancellationToken.None);

        response.AttemptId.Should().Be(77);
        response.TotalQuestions.Should().Be(180);
        response.TargetCutoff.Should().Be(280);
        response.SubjectCounts.Single(s => s.SubjectId == 1).QuestionCount.Should().Be(60);
        response.SubjectCounts.Where(s => s.SubjectId != 1).Should().OnlyContain(s => s.QuestionCount == 40);

        var attempt = attemptRepository.Invocations
            .Where(i => i.Method.Name == nameof(IAttemptRepository.AddAsync))
            .Select(i => i.Arguments[0] as Attempt)
            .OfType<Attempt>()
            .Single();
        attempt.AttemptType.Should().Be("utme_mock");
        attempt.TotalQuestions.Should().Be(180);
        attempt.SelectedQuestions.Should().HaveCount(180);

        mockRepository.Verify(
            r => r.AddSummaryAsync(It.IsAny<UtmeMockSummary>(), It.IsAny<CancellationToken>()),
            Times.Once);
        unitOfWork.Verify(
            u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<Attempt>>>(), It.IsAny<CancellationToken>()),
            Times.Once);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Handle_RejectsScienceSubjectOutsidePhyChemBio()
    {
        var subjects = new List<Subject>
        {
            BuildSubject(1, "English Language", "ENG"),
            BuildSubject(2, "Physics", "PHY"),
            BuildSubject(3, "Chemistry", "CHM"),
            BuildSubject(4, "Mathematics", "MTH")
        };
        var (handler, _, _, _) = BuildHandler(subjects, []);

        var act = () => handler.Handle(
            new StartUtmeMockCommand(1, [1, 2, 3, 4], 280, 120, null),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("InvalidMockSubjectSet");
    }

    [Fact]
    public async Task Handle_RejectsMissingEnglish()
    {
        var subjects = new List<Subject>
        {
            BuildSubject(1, "Physics", "PHY"),
            BuildSubject(2, "Chemistry", "CHM"),
            BuildSubject(3, "Biology", "BIO"),
            BuildSubject(4, "Mathematics", "MTH")
        };
        var (handler, _, _, _) = BuildHandler(subjects, []);

        var act = () => handler.Handle(
            new StartUtmeMockCommand(1, [1, 2, 3, 4], 280, 120, null),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("InvalidMockSubjectSet");
    }

    [Fact]
    public async Task Handle_MapsInsufficientQuestionFailure()
    {
        var (handler, _, mockRepository, _) = BuildHandler(BuildSubjects(), []);
        mockRepository
            .Setup(r => r.SelectWeightedMockQuestionsAsync(
                It.IsAny<IReadOnlyCollection<int>>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Subject Physics has 39 distinct questions, but 40 are required."));

        var act = () => handler.Handle(
            new StartUtmeMockCommand(1, [1, 2, 3, 4], 280, 120, null),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("MockInsufficientQuestions");
    }

    [Fact]
    public async Task Handle_RejectsTargetCutoffOutsideRange()
    {
        var (handler, _, _, _) = BuildHandler(BuildSubjects(), []);

        var act = () => handler.Handle(
            new StartUtmeMockCommand(1, [1, 2, 3, 4], 401, 120, null),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("InvalidTargetCutoff");
    }

    [Fact]
    public void Validator_RejectsNullAndDuplicateSubjectSets()
    {
        var validator = new StartUtmeMockCommandValidator();

        validator.Validate(new StartUtmeMockCommand(1, null!, 280, 120, null)).IsValid.Should().BeFalse();
        validator.Validate(new StartUtmeMockCommand(1, [1, 1, 2, 3], 280, 120, null)).IsValid.Should().BeFalse();
        validator.Validate(new StartUtmeMockCommand(1, [1, 2, 3, 4], 280, 120, null)).IsValid.Should().BeTrue();
    }

    private static (StartUtmeMockCommandHandler Handler,
        Mock<IAttemptRepository> AttemptRepository,
        Mock<IUtmeMockRepository> MockRepository,
        Mock<IUnitOfWork> UnitOfWork) BuildHandler(
        List<Subject> subjects,
        List<Question> questions)
    {
        var subjectRepository = new Mock<ISubjectRepository>();
        subjectRepository
            .Setup(r => r.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(subjects);

        var mockRepository = new Mock<IUtmeMockRepository>();
        mockRepository
            .Setup(r => r.SelectWeightedMockQuestionsAsync(
                It.IsAny<IReadOnlyCollection<int>>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(questions);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository
            .Setup(r => r.AddAsync(It.IsAny<Attempt>(), It.IsAny<CancellationToken>()))
            .Callback<Attempt, CancellationToken>((attempt, _) => EntityTestHelpers.SetId(attempt, 77))
            .Returns(Task.CompletedTask);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<Attempt>>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task<Attempt>> op, CancellationToken ct) => op(ct));

        var handler = new StartUtmeMockCommandHandler(
            subjectRepository.Object,
            mockRepository.Object,
            attemptRepository.Object,
            unitOfWork.Object);

        return (handler, attemptRepository, mockRepository, unitOfWork);
    }

    private static List<Subject> BuildSubjects() =>
    [
        BuildSubject(1, "English Language", "ENG"),
        BuildSubject(2, "Physics", "PHY"),
        BuildSubject(3, "Chemistry", "CHM"),
        BuildSubject(4, "Biology", "BIO")
    ];

    private static Subject BuildSubject(int id, string name, string code)
    {
        var subject = new Subject(name, code, id);
        EntityTestHelpers.SetId(subject, id);
        return subject;
    }

    private static List<Question> BuildQuestions(int count, int startId, int topicId)
    {
        var questions = new List<Question>(count);
        for (var i = 0; i < count; i++)
        {
            var id = startId + i;
            var question = new Question(
                topicId,
                $"Mock question {id}",
                null,
                null,
                QuestionDifficulty.Medium,
                2020,
                "JAMB",
                $"MOCK-{id}",
                false,
                null,
                new List<QuestionOption>
                {
                    new("A", "Correct", true),
                    new("B", "Wrong", false)
                });
            EntityTestHelpers.SetId(question, id);
            questions.Add(question);
        }

        return questions;
    }
}

public class TopicPrerequisiteTests
{
    [Fact]
    public void Domain_RejectsSelfLink()
    {
        var act = () => new TopicPrerequisite(5, 5);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Domain_RejectsStrengthOutsideOneToFive(int strength)
    {
        var act = () => new TopicPrerequisite(5, 6, strength);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task Handler_RejectsCycle()
    {
        var repository = new Mock<ITopicPrerequisiteRepository>();
        repository.Setup(r => r.TopicExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        repository.Setup(r => r.ExistsAsync(7, 10, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        repository.Setup(r => r.WouldCreateCycleAsync(7, 10, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var handler = new CreateTopicPrerequisiteCommandHandler(repository.Object, Mock.Of<IUnitOfWork>());

        var act = () => handler.Handle(new CreateTopicPrerequisiteCommand(7, 10), CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("InvalidPrerequisiteLink");
        repository.Verify(r => r.AddAsync(It.IsAny<TopicPrerequisite>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handler_RejectsDuplicateLink()
    {
        var repository = new Mock<ITopicPrerequisiteRepository>();
        repository.Setup(r => r.TopicExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        repository.Setup(r => r.ExistsAsync(7, 10, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var handler = new CreateTopicPrerequisiteCommandHandler(repository.Object, Mock.Of<IUnitOfWork>());

        var act = () => handler.Handle(new CreateTopicPrerequisiteCommand(7, 10), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Handler_PersistsValidLinkAndReturnsDto()
    {
        var repository = new Mock<ITopicPrerequisiteRepository>();
        repository.Setup(r => r.TopicExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        repository.Setup(r => r.ExistsAsync(7, 10, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        repository.Setup(r => r.WouldCreateCycleAsync(7, 10, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        repository
            .Setup(r => r.GetByTopicAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new TopicPrerequisiteDto(7, "Projectiles", 10, "Vectors", 4)]);
        var unitOfWork = new Mock<IUnitOfWork>();
        var handler = new CreateTopicPrerequisiteCommandHandler(repository.Object, unitOfWork.Object);

        var result = await handler.Handle(new CreateTopicPrerequisiteCommand(7, 10, 4), CancellationToken.None);

        result.PrerequisiteTopicName.Should().Be("Vectors");
        result.Strength.Should().Be(4);
        repository.Verify(
            r => r.AddAsync(
                It.Is<TopicPrerequisite>(p => p.TopicId == 7 && p.PrerequisiteTopicId == 10 && p.Strength == 4),
                It.IsAny<CancellationToken>()),
            Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Delete_ThrowsWhenLinkMissing()
    {
        var repository = new Mock<ITopicPrerequisiteRepository>();
        repository.Setup(r => r.GetAsync(7, 10, It.IsAny<CancellationToken>())).ReturnsAsync((TopicPrerequisite?)null);
        var handler = new DeleteTopicPrerequisiteCommandHandler(repository.Object, Mock.Of<IUnitOfWork>());

        var act = () => handler.Handle(new DeleteTopicPrerequisiteCommand(7, 10), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Delete_RemovesExistingLink()
    {
        var link = new TopicPrerequisite(7, 10);
        var repository = new Mock<ITopicPrerequisiteRepository>();
        repository.Setup(r => r.GetAsync(7, 10, It.IsAny<CancellationToken>())).ReturnsAsync(link);
        var unitOfWork = new Mock<IUnitOfWork>();
        var handler = new DeleteTopicPrerequisiteCommandHandler(repository.Object, unitOfWork.Object);

        var deleted = await handler.Handle(new DeleteTopicPrerequisiteCommand(7, 10), CancellationToken.None);

        deleted.Should().BeTrue();
        repository.Verify(r => r.Remove(link), Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void Validator_RejectsSelfLink()
    {
        var validator = new CreateTopicPrerequisiteCommandValidator();

        validator.Validate(new CreateTopicPrerequisiteCommand(7, 7)).IsValid.Should().BeFalse();
        validator.Validate(new CreateTopicPrerequisiteCommand(7, 10, 0)).IsValid.Should().BeFalse();
        validator.Validate(new CreateTopicPrerequisiteCommand(7, 10, 3)).IsValid.Should().BeTrue();
    }
}

public class PrerequisiteDiagnosticsTests
{
    [Fact]
    public void Rank_OnlySurfacesWeakDependentWithWeakFoundation()
    {
        var masteries = new (int TopicId, int BestScore)[]
        {
            (7, 35),
            (10, 45),
            (8, 72),
            (11, 30),
            (9, 40),
            (12, 80)
        };
        var links = new PrerequisiteLink[]
        {
            new(7, 10, 3),
            new(8, 11, 3),
            new(9, 12, 3)
        };

        var ranked = PrerequisiteDiagnostics.Rank(masteries, links);

        ranked.Should().ContainSingle();
        ranked[0].TopicId.Should().Be(7);
        ranked[0].PrerequisiteTopicId.Should().Be(10);
        ranked[0].TopicScore.Should().Be(35);
        ranked[0].PrerequisiteScore.Should().Be(45);
    }

    [Fact]
    public void Rank_OrdersByStrengthThenWeakestFoundation()
    {
        var masteries = new (int TopicId, int BestScore)[]
        {
            (7, 30),
            (10, 50),
            (11, 40),
            (8, 20),
            (12, 10)
        };
        var links = new PrerequisiteLink[]
        {
            new(7, 10, 2),
            new(8, 11, 5),
            new(7, 12, 5)
        };

        var ranked = PrerequisiteDiagnostics.Rank(masteries, links);

        ranked.Should().HaveCount(3);
        ranked[0].PrerequisiteTopicId.Should().Be(12);
        ranked[1].PrerequisiteTopicId.Should().Be(11);
        ranked[2].PrerequisiteTopicId.Should().Be(10);
    }

    [Fact]
    public void Rank_TreatsUnstartedPrerequisiteAsWeak()
    {
        var ranked = PrerequisiteDiagnostics.Rank(
            [(7, 25)],
            [new PrerequisiteLink(7, 99, 3)]);

        ranked.Should().ContainSingle();
        ranked[0].PrerequisiteScore.Should().Be(0);
    }
}

public class TagAnswerErrorTests
{
    private const int UserId = 1;
    private const int AttemptId = 5;
    private const int QuestionId = 11;

    [Fact]
    public async Task Handle_RejectsForeignAttempt()
    {
        var attempt = BuildAttempt(ownerId: 2);
        var (handler, _, _) = BuildHandler(attempt);

        var act = () => handler.Handle(
            new TagAnswerErrorCommand(UserId, AttemptId, QuestionId, AnswerErrorCategory.MisreadQuestion),
            CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Handle_RejectsUnsubmittedAttempt()
    {
        var attempt = new Attempt(UserId, 1, null, 10, 30);
        EntityTestHelpers.SetId(attempt, AttemptId);
        attempt.Answers.Add(BuildAnswer(QuestionId, isCorrect: false));
        var (handler, _, _) = BuildHandler(attempt);

        var act = () => handler.Handle(
            new TagAnswerErrorCommand(UserId, AttemptId, QuestionId, AnswerErrorCategory.MisreadQuestion),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("AttemptNotSubmitted");
    }

    [Fact]
    public async Task Handle_RejectsCorrectAnswer()
    {
        var attempt = BuildAttempt(UserId, isCorrect: true);
        var (handler, _, _) = BuildHandler(attempt);

        var act = () => handler.Handle(
            new TagAnswerErrorCommand(UserId, AttemptId, QuestionId, AnswerErrorCategory.ForgotFormula),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("CannotTagCorrectAnswer");
    }

    [Fact]
    public async Task Handle_RejectsUnknownQuestion()
    {
        var attempt = BuildAttempt(UserId);
        var (handler, _, _) = BuildHandler(attempt);

        var act = () => handler.Handle(
            new TagAnswerErrorCommand(UserId, AttemptId, 999, AnswerErrorCategory.ForgotFormula),
            CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Handle_AddsNewTagForMissedAnswer()
    {
        var attempt = BuildAttempt(UserId);
        var (handler, tagRepository, unitOfWork) = BuildHandler(attempt);

        var result = await handler.Handle(
            new TagAnswerErrorCommand(UserId, AttemptId, QuestionId, AnswerErrorCategory.UnitConversionArithmetic),
            CancellationToken.None);

        result.Category.Should().Be(AnswerErrorCategory.UnitConversionArithmetic);
        tagRepository.Verify(
            r => r.AddAsync(
                It.Is<AttemptAnswerErrorTag>(t =>
                    t.UserId == UserId
                    && t.Category == AnswerErrorCategory.UnitConversionArithmetic),
                It.IsAny<CancellationToken>()),
            Times.Once);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_UpdatesExistingTagInsteadOfDuplicating()
    {
        var attempt = BuildAttempt(UserId);
        var existing = new AttemptAnswerErrorTag(
            attempt.Answers.First().Id,
            UserId,
            AnswerErrorCategory.ForgotFormula,
            new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));
        var (handler, tagRepository, unitOfWork) = BuildHandler(attempt, existing);

        var result = await handler.Handle(
            new TagAnswerErrorCommand(UserId, AttemptId, QuestionId, AnswerErrorCategory.MisreadQuestion),
            CancellationToken.None);

        result.Category.Should().Be(AnswerErrorCategory.MisreadQuestion);
        existing.Category.Should().Be(AnswerErrorCategory.MisreadQuestion);
        tagRepository.Verify(
            r => r.AddAsync(It.IsAny<AttemptAnswerErrorTag>(), It.IsAny<CancellationToken>()),
            Times.Never);
        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_RejectsInvalidCategory()
    {
        var (handler, _, _) = BuildHandler(BuildAttempt(UserId));

        var act = () => handler.Handle(
            new TagAnswerErrorCommand(UserId, AttemptId, QuestionId, "guessed"),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>())
            .Which.Rule.Should().Be("InvalidErrorCategory");
    }

    [Fact]
    public void Validator_AllowsOnlyKnownCategories()
    {
        var validator = new TagAnswerErrorCommandValidator();

        validator.Validate(new TagAnswerErrorCommand(UserId, AttemptId, QuestionId, AnswerErrorCategory.ForgotFormula))
            .IsValid.Should().BeTrue();
        validator.Validate(new TagAnswerErrorCommand(UserId, AttemptId, QuestionId, "made_up"))
            .IsValid.Should().BeFalse();
    }

    private static Attempt BuildAttempt(int ownerId, bool isCorrect = false)
    {
        var attempt = new Attempt(ownerId, 1, null, 10, 30);
        EntityTestHelpers.SetId(attempt, AttemptId);
        var answer = BuildAnswer(QuestionId, isCorrect);
        EntityTestHelpers.SetId(answer, 101);
        attempt.Answers.Add(answer);
        attempt.Complete(isCorrect ? 1 : 0, 120);
        return attempt;
    }

    private static AttemptAnswer BuildAnswer(int questionId, bool isCorrect)
    {
        var answer = new AttemptAnswer(questionId, 201, 45);
        answer.MarkCorrect(isCorrect);
        return answer;
    }

    private static (TagAnswerErrorCommandHandler Handler,
        Mock<IAttemptErrorTagRepository> TagRepository,
        Mock<IUnitOfWork> UnitOfWork) BuildHandler(
        Attempt attempt,
        AttemptAnswerErrorTag? existingTag = null)
    {
        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository
            .Setup(r => r.GetByIdAsync(AttemptId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(attempt);

        var tagRepository = new Mock<IAttemptErrorTagRepository>();
        tagRepository
            .Setup(r => r.GetAsync(It.IsAny<int>(), UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTag);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = new TagAnswerErrorCommandHandler(
            attemptRepository.Object,
            tagRepository.Object,
            unitOfWork.Object);

        return (handler, tagRepository, unitOfWork);
    }
}

public class ErrorTaxonomyTests
{    [Fact]
    public void Analyze_HidesPrimaryCategoryUntilFiveMissesAreTagged()
    {
        var result = ErrorTaxonomy.Analyze(
        [
            new ErrorCategoryCount(AnswerErrorCategory.ForgotFormula, 3),
            new ErrorCategoryCount(AnswerErrorCategory.MisreadQuestion, 1)
        ]);

        result.TotalTagged.Should().Be(4);
        result.HasSufficientData.Should().BeFalse();
        result.Primary.Should().BeNull();
        result.Categories.Should().HaveCount(2);
    }

    [Fact]
    public void Analyze_SurfacesPrimaryCategoryOnceThresholdIsReached()
    {
        var result = ErrorTaxonomy.Analyze(
        [
            new ErrorCategoryCount(AnswerErrorCategory.ForgotFormula, 2),
            new ErrorCategoryCount(AnswerErrorCategory.MisreadQuestion, 3)
        ]);

        result.TotalTagged.Should().Be(5);
        result.HasSufficientData.Should().BeTrue();
        result.Primary.Should().NotBeNull();
        result.Primary!.Value.Category.Should().Be(AnswerErrorCategory.MisreadQuestion);
        result.Primary!.Value.Share.Should().Be(60);
    }

    [Fact]
    public void Analyze_OrdersByCountThenCategoryAndRoundsShares()
    {
        var result = ErrorTaxonomy.Analyze(
        [
            new ErrorCategoryCount(AnswerErrorCategory.MisreadQuestion, 4),
            new ErrorCategoryCount(AnswerErrorCategory.ForgotFormula, 4),
            new ErrorCategoryCount(AnswerErrorCategory.UnitConversionArithmetic, 2)
        ]);

        result.Categories.Select(c => c.Category).Should().Equal(
            AnswerErrorCategory.ForgotFormula,
            AnswerErrorCategory.MisreadQuestion,
            AnswerErrorCategory.UnitConversionArithmetic);
        result.Categories.Select(c => c.Share).Should().Equal(40, 40, 20);
        result.Primary!.Value.Category.Should().Be(AnswerErrorCategory.ForgotFormula);
    }

    [Fact]
    public void Analyze_IgnoresUnknownAndZeroCountCategories()
    {
        var result = ErrorTaxonomy.Analyze(
        [
            new ErrorCategoryCount("made_up", 9),
            new ErrorCategoryCount(AnswerErrorCategory.ForgotFormula, 0),
            new ErrorCategoryCount(AnswerErrorCategory.DidNotUnderstandConcept, 5)
        ]);

        result.TotalTagged.Should().Be(5);
        result.HasSufficientData.Should().BeTrue();
        result.Categories.Should().ContainSingle();
        result.Categories[0].Category.Should().Be(AnswerErrorCategory.DidNotUnderstandConcept);
    }

    [Fact]
    public void Analyze_EmptyInputReportsNoData()
    {
        var result = ErrorTaxonomy.Analyze([]);

        result.TotalTagged.Should().Be(0);
        result.HasSufficientData.Should().BeFalse();
        result.Primary.Should().BeNull();
        result.Categories.Should().BeEmpty();
    }
}

public class RecurrenceWeightedSamplerTests
{
    [Fact]
    public void Sample_PrefersRecurringTopicWithoutLettingItTakeEverything()
    {
        var pools = new[]
        {
            new WeightedPool<int>(1, 10, Enumerable.Range(0, 10).ToList()),
            new WeightedPool<int>(2, 0.01, Enumerable.Range(100, 10).ToList())
        };

        var sample = RecurrenceWeightedSampler.Sample(pools, 5, new Random(7));

        sample.Should().HaveCount(5);
        sample.Count(x => x < 100).Should().Be(4);
        sample.Count(x => x >= 100).Should().Be(1);
    }

    [Fact]
    public void Sample_IsDeterministicForTheSameSeedAndPools()
    {
        static List<WeightedPool<int>> Pools() =>
        [
            new(1, 0.4, Enumerable.Range(1, 12).ToList()),
            new(2, 0.3, Enumerable.Range(100, 12).ToList()),
            new(3, 0.2, Enumerable.Range(200, 12).ToList())
        ];

        var first = RecurrenceWeightedSampler.Sample(Pools(), 12, new Random(1234));
        var second = RecurrenceWeightedSampler.Sample(Pools(), 12, new Random(1234));

        first.Should().Equal(second);
        first.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Sample_UsesSingleTopicWhenItIsTheOnlySource()
    {
        var sample = RecurrenceWeightedSampler.Sample(
            [new WeightedPool<int>(1, 1, [1, 2, 3, 4, 5])],
            3,
            new Random(1));

        sample.Should().HaveCount(3);
        sample.Should().OnlyHaveUniqueItems();
        sample.Should().OnlyContain(x => x >= 1 && x <= 5);
    }

    [Fact]
    public void Sample_StopsWhenPoolsRunDry()
    {
        var sample = RecurrenceWeightedSampler.Sample(
            [new WeightedPool<int>(1, 1, [1]), new WeightedPool<int>(2, 1, [2])],
            5,
            new Random(1));

        sample.Should().BeEquivalentTo([1, 2]);
    }

    [Fact]
    public void Sample_ReturnsEmptyForNonPositiveCount()
    {
        RecurrenceWeightedSampler.Sample([new WeightedPool<int>(1, 1, [1])], 0, new Random(1))
            .Should().BeEmpty();
        RecurrenceWeightedSampler.Sample([new WeightedPool<int>(1, 1, [1])], -3, new Random(1))
            .Should().BeEmpty();
    }
}
