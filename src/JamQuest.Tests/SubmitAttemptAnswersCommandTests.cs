using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Attempts.Commands;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using Moq;

namespace JamQuest.Tests;

public class SubmitAttemptAnswersCommandTests
{
    [Fact]
    public async Task Submit_PersistsAnswersAndScoresThem()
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
        attemptRepository
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetBySubjectIdAsync(subjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Question> { questionOne, questionTwo });

        var masteryRepository = new Mock<ISubtopicMasteryRepository>();
        masteryRepository
            .Setup(r => r.GetByUserAndSubtopicAsync(userId, subtopicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SubtopicMastery?)null);
        masteryRepository
            .Setup(r => r.AddAsync(It.IsAny<SubtopicMastery>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        masteryRepository
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var streakRepository = new Mock<IUserStreakRepository>();
        streakRepository
            .Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserStreak?)null);
        streakRepository
            .Setup(r => r.AddAsync(It.IsAny<UserStreak>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        streakRepository
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object);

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

        attemptRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        masteryRepository.Verify(r => r.AddAsync(It.IsAny<SubtopicMastery>(), It.IsAny<CancellationToken>()), Times.Once);
        streakRepository.Verify(r => r.AddAsync(It.IsAny<UserStreak>(), It.IsAny<CancellationToken>()), Times.Once);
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
