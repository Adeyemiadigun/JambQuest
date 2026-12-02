using FluentAssertions;
using JamQuest.Application.Features.Attempts.Commands;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using Moq;

namespace JamQuest.Tests;

public class MistakeBankAndSmartRetakeTests
{
    [Fact]
    public void MistakeBank_SameUtcDateDoesNotDoubleCredit()
    {
        var date1 = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var entry = new MistakeBankEntry(1, 10, 7, date1);

        entry.RecordCorrect(DateOnly.FromDateTime(date1), date1).Should().BeFalse();
        entry.RecordCorrect(DateOnly.FromDateTime(date1), date1.AddMinutes(10)).Should().BeFalse();

        entry.ConsecutiveCorrect.Should().Be(1);
        entry.Status.Should().Be(MistakeStatus.Active);
    }

    [Fact]
    public void MistakeBank_SeparateUtcDayCreditsAndResolves()
    {
        var day1 = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var entry = new MistakeBankEntry(1, 10, 7, day1);

        entry.RecordCorrect(new DateOnly(2026, 12, 1), day1);
        var resolved = entry.RecordCorrect(new DateOnly(2026, 12, 2), day1.AddDays(1));

        resolved.Should().BeTrue();
        entry.Status.Should().Be(MistakeStatus.Resolved);
    }

    [Fact]
    public void MistakeBank_WrongAfterResolveReopensWithRelapse()
    {
        var day1 = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var entry = new MistakeBankEntry(1, 10, 7, day1);
        entry.RecordCorrect(new DateOnly(2026, 12, 1), day1);
        entry.RecordCorrect(new DateOnly(2026, 12, 2), day1.AddDays(1));

        entry.RecordMiss(day1.AddDays(2));

        entry.Status.Should().Be(MistakeStatus.Active);
        entry.RelapseCount.Should().Be(1);
        entry.TimesMissed.Should().Be(2);
        entry.ConsecutiveCorrect.Should().Be(0);
    }

    [Fact]
    public async Task SmartRetake_RejectsPassedSourceAttempt()
    {
        var attempt = new Attempt(1, 1, 7, 10, 30);
        attempt.Complete(8, 300);
        EntityTestHelpers.SetId(attempt, 20);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository.Setup(r => r.GetByIdReadOnlyAsync(20, It.IsAny<CancellationToken>())).ReturnsAsync(attempt);

        var handler = new CreateSmartRetakeCommandHandler(
            attemptRepository.Object,
            Mock.Of<ISubjectRepository>(),
            Mock.Of<IMistakeBankRepository>(),
            Mock.Of<IQuestionRepository>(),
            Mock.Of<IUnitOfWork>());

        var action = () => handler.Handle(new CreateSmartRetakeCommand(1, 20, 1, 7, 10, 30), CancellationToken.None);

        await action.Should().ThrowAsync<BusinessRuleViolationException>()
            .Where(ex => ex.Rule == "SourceAttemptNotFailed");
    }

    [Fact]
    public async Task SmartRetake_RejectsInvalidQuestionCount()
    {
        var attemptRepository = new Mock<IAttemptRepository>();
        var handler = new CreateSmartRetakeCommandHandler(
            attemptRepository.Object,
            Mock.Of<ISubjectRepository>(),
            Mock.Of<IMistakeBankRepository>(),
            Mock.Of<IQuestionRepository>(),
            Mock.Of<IUnitOfWork>());

        var action = () => handler.Handle(new CreateSmartRetakeCommand(1, 20, 1, 7, 4, 30), CancellationToken.None);

        await action.Should().ThrowAsync<BusinessRuleViolationException>()
            .Where(ex => ex.Rule == "InvalidQuestionCount");
    }

    [Fact]
    public async Task SmartRetake_SelectsScopedMistakesSiblingsAndFallbacksInTransaction()
    {
        var failedSource = new Attempt(1, 2, null, 10, 30);
        failedSource.Complete(4, 300);
        EntityTestHelpers.SetId(failedSource, 20);

        var missedQuestion = new Question(10, "Original?", "Exp", null, "easy", 2023, "JAMB", "JAMB 2023 Q1", false, null, [new("A", "Opt A", true), new("B", "Opt B", false)]);
        EntityTestHelpers.SetId(missedQuestion, 100);
        missedQuestion.ModelInstances.Add(new QuestionModelInstance(500, 100, 2023, "exact"));

        var siblingReworded = new Question(10, "Reworded?", "Exp", null, "easy", 2024, "JAMB", "JAMB 2024 Q2", false, null, [new("A", "Opt A", true), new("B", "Opt B", false)]);
        EntityTestHelpers.SetId(siblingReworded, 101);
        siblingReworded.ModelInstances.Add(new QuestionModelInstance(500, 101, 2024, "reworded"));

        var siblingNumbers = new Question(10, "Numbers?", "Exp", null, "easy", 2024, "JAMB", "JAMB 2024 Q3", false, null, [new("A", "Opt A", true), new("B", "Opt B", false)]);
        EntityTestHelpers.SetId(siblingNumbers, 102);
        siblingNumbers.ModelInstances.Add(new QuestionModelInstance(500, 102, 2024, "numbers"));

        var mistake = new MistakeBankEntry(1, 100, 10, DateTime.UtcNow);
        EntityTestHelpers.SetId(mistake, 9);
        typeof(MistakeBankEntry).GetProperty(nameof(MistakeBankEntry.Question))!.SetValue(mistake, missedQuestion);

        var attemptRepo = new Mock<IAttemptRepository>();
        attemptRepo.Setup(r => r.GetByIdReadOnlyAsync(20, It.IsAny<CancellationToken>())).ReturnsAsync(failedSource);
        attemptRepo.Setup(r => r.AddAsync(It.IsAny<Attempt>(), It.IsAny<CancellationToken>()))
            .Callback<Attempt, CancellationToken>((a, _) => EntityTestHelpers.SetId(a, 55))
            .Returns(Task.CompletedTask);

        var mistakeRepo = new Mock<IMistakeBankRepository>();
        mistakeRepo.Setup(r => r.GetActiveForUserByScopeAsync(1, 2, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([mistake]);

        var questionRepo = new Mock<IQuestionRepository>();
        questionRepo.Setup(r => r.GetSiblingsByModelIdsAsync(
                2,
                null,
                It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 500 })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([siblingReworded, siblingNumbers]);
        questionRepo.Setup(r => r.GetIdsByTopicIdsAsync(
                It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 10 })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, List<int>> { [10] = [100, 101, 102, 103, 104] });

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        unitOfWork.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task> op, CancellationToken ct) => op(ct));

        var handler = new CreateSmartRetakeCommandHandler(
            attemptRepo.Object,
            Mock.Of<ISubjectRepository>(),
            mistakeRepo.Object,
            questionRepo.Object,
            unitOfWork.Object);

        var response = await handler.Handle(new CreateSmartRetakeCommand(1, 20, 2, null, 5, 30), CancellationToken.None);

        response.AttemptId.Should().Be(55);
        response.TotalQuestions.Should().Be(5);
        response.Items.Select(i => (i.QuestionId, i.Role)).Should().Equal(
            (100, "missed"),
            (102, "sibling"),
            (101, "sibling"),
            (103, "fallback"),
            (104, "fallback"));
        unitOfWork.Verify(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
