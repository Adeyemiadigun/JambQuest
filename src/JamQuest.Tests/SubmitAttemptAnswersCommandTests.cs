using FluentAssertions;
using JamQuest.Application.Features.Attempts.Commands;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using Moq;

namespace JamQuest.Tests;

public class SubmitAttemptAnswersCommandTests
{
    [Fact]
    public async Task Submit_PersistsAnswersScoresThemAndStartsDayOneStreak()
    {
        const int userId = 1;
        const int subjectId = 2;
        const int subtopicId = 7;
        const int attemptId = 5;

        var subtopic = new Subtopic(1, "Motion", 1);
        EntityTestHelpers.SetId(subtopic, subtopicId);

        var questionOne = BuildQuestion(11, subtopic, "Q1", "A", "B");
        var questionTwo = BuildQuestion(12, subtopic, "Q2", "C", "D");

        var attempt = new Attempt(userId, subjectId, subtopicId, 2, 30);
        EntityTestHelpers.SetId(attempt, attemptId);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository
            .Setup(r => r.GetByIdAsync(attemptId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(attempt);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetByIdsForAttemptAsync(subjectId, subtopicId, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Question> { questionOne, questionTwo });

        var masteryRepository = new Mock<ISubtopicMasteryRepository>();
        masteryRepository
            .Setup(r => r.GetByUserAndSubtopicsAsync(userId, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        masteryRepository
            .Setup(r => r.AddAsync(It.IsAny<SubtopicMastery>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        UserStreak? createdStreak = null;
        var streakRepository = new Mock<IUserStreakRepository>();
        streakRepository
            .Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserStreak?)null);
        streakRepository
            .Setup(r => r.AddAsync(It.IsAny<UserStreak>(), It.IsAny<CancellationToken>()))
            .Callback<UserStreak, CancellationToken>((s, _) => createdStreak = s)
            .Returns(Task.CompletedTask);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object,
            unitOfWork.Object);

        var command = new SubmitAttemptAnswersCommand(
            userId,
            attemptId,
            new List<SubmitAnswerDto>
            {
                new(questionOne.Id, 101),
                new(questionTwo.Id, 201)
            });

        var response = await handler.Handle(command, CancellationToken.None);

        response.Score.Should().Be(1);
        response.TotalQuestions.Should().Be(2);
        response.Percentage.Should().Be(50);
        response.Results.Should().HaveCount(2);
        response.Results[0].IsCorrect.Should().BeTrue();
        response.Results[1].IsCorrect.Should().BeFalse();

        attempt.IsCompleted.Should().BeTrue();
        attempt.Answers.Should().HaveCount(2);
        attempt.Answers.Single(a => a.QuestionId == questionOne.Id).IsCorrect.Should().BeTrue();
        attempt.Answers.Single(a => a.QuestionId == questionTwo.Id).IsCorrect.Should().BeFalse();

        createdStreak.Should().NotBeNull();
        createdStreak!.CurrentStreak.Should().Be(1);
        createdStreak.LongestStreak.Should().Be(1);

        unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        masteryRepository.Verify(r => r.AddAsync(It.IsAny<SubtopicMastery>(), It.IsAny<CancellationToken>()), Times.Once);
        streakRepository.Verify(r => r.AddAsync(It.IsAny<UserStreak>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Submit_PartialOneQuestionOutOfTen_CannotGameSubtopicMastery()
    {
        var subtopic = new Subtopic(1, "Motion", 1);
        EntityTestHelpers.SetId(subtopic, 7);
        var questionOne = BuildQuestion(11, subtopic, "Q1", "A", "B");

        var attempt = new Attempt(1, 2, 7, totalQuestions: 10, timeLimitMinutes: 30);
        EntityTestHelpers.SetId(attempt, 5);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(attempt);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetByIdsForAttemptAsync(2, 7, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([questionOne]);

        SubtopicMastery? savedMastery = null;
        var masteryRepository = new Mock<ISubtopicMasteryRepository>();
        masteryRepository
            .Setup(r => r.GetByUserAndSubtopicsAsync(1, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        masteryRepository
            .Setup(r => r.AddAsync(It.IsAny<SubtopicMastery>(), It.IsAny<CancellationToken>()))
            .Callback<SubtopicMastery, CancellationToken>((m, _) => savedMastery = m)
            .Returns(Task.CompletedTask);

        var streakRepository = new Mock<IUserStreakRepository>();
        streakRepository.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new UserStreak(1));

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object,
            unitOfWork.Object);

        var response = await handler.Handle(new SubmitAttemptAnswersCommand(1, 5, [new(11, 101)]), CancellationToken.None);

        response.Score.Should().Be(1);
        response.Percentage.Should().Be(10);
        response.Passed.Should().BeFalse();
        savedMastery.Should().NotBeNull();
        savedMastery!.BestScore.Should().Be(10);
        savedMastery.IsMastered.Should().BeFalse();
    }

    [Fact]
    public async Task Submit_AfterTimeLimitExceeded_IsRejected()
    {
        var attempt = new Attempt(1, 2, 7, totalQuestions: 2, timeLimitMinutes: 5);
        EntityTestHelpers.SetId(attempt, 5);
        EntityTestHelpers.SetPrivateProperty(attempt, nameof(Attempt.StartedAt), DateTime.UtcNow.AddMinutes(-10));

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(attempt);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            Mock.Of<IQuestionRepository>(),
            Mock.Of<ISubtopicMasteryRepository>(),
            Mock.Of<IUserStreakRepository>(),
            Mock.Of<IUnitOfWork>());

        var act = () => handler.Handle(new SubmitAttemptAnswersCommand(1, 5, [new(11, 101)]), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>()
            .Where(ex => ex.Rule == "AttemptTimeLimitExceeded");
    }

    [Fact]
    public async Task Submit_WhenAlreadyCompleted_ThrowsConflict()
    {
        var attempt = new Attempt(1, 2, 7, totalQuestions: 2, timeLimitMinutes: 30);
        EntityTestHelpers.SetId(attempt, 5);
        attempt.Complete(1, 10);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(attempt);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            Mock.Of<IQuestionRepository>(),
            Mock.Of<ISubtopicMasteryRepository>(),
            Mock.Of<IUserStreakRepository>(),
            Mock.Of<IUnitOfWork>());

        var act = () => handler.Handle(new SubmitAttemptAnswersCommand(1, 5, [new(11, 101)]), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Submit_WithDuplicateQuestionIds_IsRejected()
    {
        var attempt = new Attempt(1, 2, 7, 2, 30);
        EntityTestHelpers.SetId(attempt, 5);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(attempt);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            Mock.Of<IQuestionRepository>(),
            Mock.Of<ISubtopicMasteryRepository>(),
            Mock.Of<IUserStreakRepository>(),
            Mock.Of<IUnitOfWork>());

        var command = new SubmitAttemptAnswersCommand(1, 5, [new(11, 101), new(11, 101)]);

        var action = async () => await handler.Handle(command, CancellationToken.None);

        await action.Should().ThrowAsync<BusinessRuleViolationException>()
            .Where(ex => ex.Rule == "DuplicateAnswers");
    }

    [Fact]
    public async Task Submit_WithOptionNotBelongingToQuestion_IsRejected()
    {
        var subtopic = new Subtopic(1, "Motion", 1);
        EntityTestHelpers.SetId(subtopic, 7);
        var question = BuildQuestion(11, subtopic, "Q1", "A", "B");

        var attempt = new Attempt(1, 2, 7, 1, 30);
        EntityTestHelpers.SetId(attempt, 5);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(attempt);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetByIdsForAttemptAsync(2, 7, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([question]);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            questionRepository.Object,
            Mock.Of<ISubtopicMasteryRepository>(),
            Mock.Of<IUserStreakRepository>(),
            Mock.Of<IUnitOfWork>());

        var command = new SubmitAttemptAnswersCommand(1, 5, [new(11, 9999)]);

        var action = async () => await handler.Handle(command, CancellationToken.None);

        await action.Should().ThrowAsync<BusinessRuleViolationException>()
            .Where(ex => ex.Rule == "InvalidOption");
    }

    [Fact]
    public async Task Submit_ByAnotherUser_ThrowsForbidden()
    {
        var attempt = new Attempt(99, 2, 7, 1, 30);
        EntityTestHelpers.SetId(attempt, 5);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(attempt);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            Mock.Of<IQuestionRepository>(),
            Mock.Of<ISubtopicMasteryRepository>(),
            Mock.Of<IUserStreakRepository>(),
            Mock.Of<IUnitOfWork>());

        var command = new SubmitAttemptAnswersCommand(1, 5, [new(11, 101)]);

        var action = async () => await handler.Handle(command, CancellationToken.None);

        await action.Should().ThrowAsync<ForbiddenException>();
    }

    private static Question BuildQuestion(int questionId, Subtopic subtopic, string text, string correctLetter, string wrongLetter)
    {
        var correct = new QuestionOption(correctLetter, "Correct", true);
        var wrong = new QuestionOption(wrongLetter, "Wrong", false);
        EntityTestHelpers.SetId(correct, correctLetter == "A" ? 101 : 202);
        EntityTestHelpers.SetId(wrong, correctLetter == "A" ? 102 : 201);
        EntityTestHelpers.SetPrivateProperty(correct, nameof(QuestionOption.QuestionId), questionId);
        EntityTestHelpers.SetPrivateProperty(wrong, nameof(QuestionOption.QuestionId), questionId);

        var question = new Question(
            subtopic.Id,
            text,
            null,
            null,
            "medium",
            2000,
            "JAMB",
            "2000:Q1",
            false,
            null,
            new[] { correct, wrong });
        EntityTestHelpers.SetId(question, questionId);
        EntityTestHelpers.SetPrivateProperty(question, nameof(Question.Subtopic), subtopic);
        return question;
    }
}
