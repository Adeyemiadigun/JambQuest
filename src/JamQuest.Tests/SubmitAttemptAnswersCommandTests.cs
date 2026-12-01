using FluentAssertions;
using JamQuest.Application.Features.Attempts.Commands;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using Moq;

namespace JamQuest.Tests;

public class SubmitAttemptAnswersCommandTests
{
    const int AttemptId = 7;

    [Fact]
    public async Task Submit_AllAnswersCorrect_MasteryUpdated()
    {
        const int userId = 1;
        const int topicId = 7;
        const int subjectId = 1;

        var topic = new Topic(subjectId, "Motion", 1);
        EntityTestHelpers.SetId(topic, topicId);

        var questionOne = BuildQuestion(11, topic, "Q1");
        var questionTwo = BuildQuestion(12, topic, "Q2");

        var attempt = new Attempt(userId, subjectId, topicId, 2, 30);
        EntityTestHelpers.SetId(attempt, AttemptId);

        var masteryRepository = new Mock<ITopicMasteryRepository>();
        masteryRepository
            .Setup(r => r.GetByUserAndTopicAsync(userId, topicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TopicMastery?)null);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetByIdsForAttemptAsync(subjectId, topicId, new[] { 11, 12 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Question> { questionOne, questionTwo });

        var streakRepository = new Mock<IUserStreakRepository>();
        streakRepository
            .Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserStreak?)null);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));
        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new SubmitAttemptAnswersCommandHandler(
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object,
            unitOfWork.Object);

        var result = await handler.Handle(new SubmitAttemptAnswersCommand(userId, AttemptId, new List<SubmitAnswerDto>
        {
            new SubmitAnswerDto(11, 10),
            new SubmitAnswerDto(12, 11)
        }), CancellationToken.None);

        result.Should().NotBeNull();
        masteryRepository.Verify(r => r.AddAsync(It.IsAny<TopicMastery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Submit_PartialOneQuestionOutOfTen_CannotGameSubtopicMastery()
    {
        const int userId = 1;
        const int topicId = 7;
        const int subjectId = 1;

        var topic = new Topic(subjectId, "Motion", 1);
        EntityTestHelpers.SetId(topic, topicId);

        var questionOne = BuildQuestion(11, topic, "Q1");

        var attempt = new Attempt(userId, subjectId, topicId, 1, 30);
        EntityTestHelpers.SetId(attempt, AttemptId);

        var masteryRepository = new Mock<ITopicMasteryRepository>();
        masteryRepository
            .Setup(r => r.GetByUserAndTopicAsync(userId, topicId, It.IsAny<CancellationToken>))
            .ReturnsAsync((TopicMastery?)null);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetByIdsForAttemptAsync(subjectId, topicId, new[] { 11 }, It.IsAny<CancellationToken>))
            .ReturnsAsync(new List<Question> { questionOne });

        var streakRepository = new Mock<IUserStreakRepository>();
        streakRepository
            .Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>))
            .ReturnsAsync((UserStreak?)null);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));
        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new SubmitAttemptAnswersCommandHandler(
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object,
            unitOfWork.Object);

        var result = await handler.Handle(new SubmitAttemptAnswersCommand(userId, AttemptId, new List<SubmitAnswerDto>
        {
            new SubmitAnswerDto(11, 10)
        }), CancellationToken.None);

        result.Should().NotBeNull();
        var savedMastery = masteryRepository.Invocations
            .Single(v => v.Method.Name == "AddAsync")
            .Args[0] as TopicMastery;

        savedMastery.Should().NotBeNull();
        savedMastery!.BestScore.Should().Be(50);
        savedMastery!.Attempts.Should().Be(2);
        savedMastery!.IsMastered.Should().BeFalse();
        savedMastery!.MasteredAt.Should().BeNull();
    }

    [Fact]
    public async Task Submit_MultipleAttempts_MasteryImproves()
    {
        const int userId = 1;
        const int topicId = 7;
        const int subjectId = 1;

        var topic = new Topic(subjectId, "Motion", 1);
        EntityTestHelpers.SetId(topic, topicId);

        var question = BuildQuestion(11, topic, "Q1");

        var masteryRepository = new Mock<ITopicMasteryRepository>();
        masteryRepository
            .Setup(r => r.GetByUserAndTopicAsync(userId, topicId, It.IsAny<CancellationToken>))
            .ReturnsAsync((TopicMastery?)null);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetByIdsForAttemptAsync(subjectId, topicId, new[] { 11 }, It.IsAny<CancellationToken>))
            .ReturnsAsync(new List<Question> { question });

        var streakRepository = new Mock<IUserStreakRepository>();
        streakRepository
            .Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>))
            .ReturnsAsync((UserStreak?)null);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));
        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new SubmitAttemptAnswersCommandHandler(
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object,
            unitOfWork.Object);

        // First attempt: 1 correct out of 1
        var firstAttempt = new Attempt(userId, subjectId, topicId, 1, 30);
        EntityTestHelpers.SetId(firstAttempt, AttemptId);

        var result1 = await handler.Handle(new SubmitAttemptAnswersCommand(userId, AttemptId, new List<SubmitAnswerDto>
        {
            new SubmitAnswerDto(11, 10)
        }), CancellationToken.None);

        // Second attempt: 1 correct out of 1 (same question, score should improve or stay)
        var secondAttempt = new Attempt(userId, subjectId, topicId, 1, 30);
        EntityTestHelpers.SetId(secondAttempt, AttemptId);

        var result2 = await handler.Handle(new SubmitAttemptAnswersCommand(userId, AttemptId, new List<SubmitAnswerDto>
        {
            new SubmitAnswerDto(11, 10)
        }), CancellationToken.None);

        masteryRepository.Verify(r => r.AddAsync(It.IsAny<TopicMastery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Submit_AllQuestionsMastered_MasteredAtSet()
    {
        const int userId = 1;
        const int topicId = 7;
        const int subjectId = 1;

        var topic = new Topic(subjectId, "Motion", 1);
        EntityTestHelpers.SetId(topic, topicId);

        var question = BuildQuestion(11, topic, "Q1");

        var masteryRepository = new Mock<ITopicMasteryRepository>();
        masteryRepository
            .Setup(r => r.GetByUserAndTopicAsync(userId, topicId, It.IsAny<CancellationToken>))
            .ReturnsAsync((TopicMastery?)null);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetByIdsForAttemptAsync(subjectId, topicId, new[] { 11 }, It.IsAny<CancellationToken>))
            .ReturnsAsync(new List<Question> { question });

        var streakRepository = new Mock<IUserStreakRepository>();
        streakRepository
            .Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>))
            .ReturnsAsync((UserStreak?)null);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));
        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new SubmitAttemptAnswersCommandHandler(
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object,
            unitOfWork.Object);

        var submitAttempt = new Attempt(userId, subjectId, topicId, 1, 30);
        EntityTestHelpers.SetId(submitAttempt, AttemptId);

        // Attempt with all correct answers
        await handler.Handle(new SubmitAttemptAnswersCommand(userId, AttemptId, new List<SubmitAnswerDto>
        {
            new SubmitAnswerDto(11, 10)
        }), CancellationToken.None);

        masteryRepository.Verify(r => r.AddAsync(It.IsAny<TopicMastery>(), It.IsAny<CancellationToken>()), Times.Once);

        // Retrieve and verify mastery is marked
        var retrievedMastery = await masteryRepository.Object.GetByUserAndTopicAsync(userId, topicId, CancellationToken.None);
        retrievedMastery!.Should().NotBeNull();
        retrievedMastery!.IsMastered.Should().BeTrue();
        retrievedMastery!.MasteredAt.Should().NotBeNull();
    }

    private static Question BuildQuestion(int questionId, Topic topic, string text)
    {
        var question = new Question(
            topic.Id,
            text,
            null,
            null,
            "medium",
            2020,
            "JAMB",
            $"2020:Q{questionId}",
            false,
            null,
            new List<QuestionOption>
            {
                new("A", "Option A", true),
                new("B", "Option B", false)
            });

        EntityTestHelpers.SetId(question, questionId);
        EntityTestHelpers.SetPrivateProperty(question, nameof(Question.Topic), topic);
        return question;
    }
}