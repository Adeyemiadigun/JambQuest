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
}
