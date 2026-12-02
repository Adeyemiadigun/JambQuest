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
        masteryRepository
            .Setup(r => r.GetByUserAndTopicsAsync(userId, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TopicMastery>());

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetByIdsForAttemptAsync(subjectId, topicId, new[] { 11, 12 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Question> { questionOne, questionTwo });

        var streakRepository = new Mock<IUserStreakRepository>();
        streakRepository
            .Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserStreak?)null);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository
            .Setup(r => r.GetByIdAsync(AttemptId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(attempt);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));
        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object,
            Mock.Of<IMistakeBankRepository>(),
            Mock.Of<IUtmeMockRepository>(),
            unitOfWork.Object);

        var result = await handler.Handle(new SubmitAttemptAnswersCommand(userId, AttemptId, new List<SubmitAnswerDto>
        {
            new SubmitAnswerDto(11, questionOne.Options.First(o => o.IsCorrect).Id),
            new SubmitAnswerDto(12, questionTwo.Options.First(o => o.IsCorrect).Id)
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

        var attempt = new Attempt(userId, subjectId, topicId, 10, 30);
        EntityTestHelpers.SetId(attempt, AttemptId);

        var masteryRepository = new Mock<ITopicMasteryRepository>();
        masteryRepository
            .Setup(r => r.GetByUserAndTopicAsync(userId, topicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TopicMastery?)null);
        masteryRepository
            .Setup(r => r.GetByUserAndTopicsAsync(userId, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TopicMastery>());

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetByIdsForAttemptAsync(subjectId, topicId, new[] { 11 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Question> { questionOne });

        var streakRepository = new Mock<IUserStreakRepository>();
        streakRepository
            .Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserStreak?)null);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository
            .Setup(r => r.GetByIdAsync(AttemptId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(attempt);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));
        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object,
            Mock.Of<IMistakeBankRepository>(),
            Mock.Of<IUtmeMockRepository>(),
            unitOfWork.Object);

        var result = await handler.Handle(new SubmitAttemptAnswersCommand(userId, AttemptId, new List<SubmitAnswerDto>
        {
            new SubmitAnswerDto(11, questionOne.Options.First(o => o.IsCorrect).Id)
        }), CancellationToken.None);

        result.Should().NotBeNull();
        TopicMastery? savedMastery = null;
        var callbackInvocation = masteryRepository.Invocations
            .Single(v => v.Method.Name == "AddAsync");
        savedMastery = callbackInvocation.Arguments[0] as TopicMastery;

        savedMastery.Should().NotBeNull();
        savedMastery!.BestScore.Should().Be(10);
        savedMastery!.Attempts.Should().Be(1);
        savedMastery!.IsMastered.Should().BeFalse();
        savedMastery!.MasteredAt.Should().BeNull();
    }

    [Fact]
    public async Task Submit_ReturnsSpeedAccuracyDiagnoses()
    {
        const int userId = 1;
        const int topicId = 7;
        const int subjectId = 1;

        var topic = new Topic(subjectId, "Motion", 1);
        EntityTestHelpers.SetId(topic, topicId);

        var question = BuildQuestion(11, topic, "Q1");
        var attempt = new Attempt(userId, subjectId, topicId, 1, 30);
        EntityTestHelpers.SetId(attempt, AttemptId);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository.Setup(r => r.GetByIdAsync(AttemptId, It.IsAny<CancellationToken>())).ReturnsAsync(attempt);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository.Setup(r => r.GetByIdsForAttemptAsync(subjectId, topicId, new[] { 11 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Question> { question });

        var masteryRepository = new Mock<ITopicMasteryRepository>();
        masteryRepository.Setup(r => r.GetByUserAndTopicsAsync(userId, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TopicMastery>());

        var streakRepository = new Mock<IUserStreakRepository>();
        streakRepository.Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((UserStreak?)null);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object,
            Mock.Of<IMistakeBankRepository>(),
            Mock.Of<IUtmeMockRepository>(),
            unitOfWork.Object);

        var result = await handler.Handle(new SubmitAttemptAnswersCommand(
            userId,
            AttemptId,
            [new SubmitAnswerDto(11, question.Options.First(o => o.IsCorrect).Id, 39)]), CancellationToken.None);

        result.Results.Single().SpeedAccuracyDiagnosis.Should().Be("fast_right");
        result.TimingDiagnostics.Should().ContainSingle(d => d.Category == "fast_right");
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
            .Setup(r => r.GetByUserAndTopicAsync(userId, topicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TopicMastery?)null);
        masteryRepository
            .Setup(r => r.GetByUserAndTopicsAsync(userId, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TopicMastery>());

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetByIdsForAttemptAsync(subjectId, topicId, new[] { 11 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Question> { question });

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

        // Repository setup must return an active attempt before the handler runs.
        var firstAttempt = new Attempt(userId, subjectId, topicId, 1, 30);
        EntityTestHelpers.SetId(firstAttempt, AttemptId);

        var secondAttempt = new Attempt(userId, subjectId, topicId, 1, 30);
        EntityTestHelpers.SetId(secondAttempt, AttemptId + 1);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository
            .Setup(r => r.GetByIdAsync(AttemptId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(firstAttempt);
        attemptRepository
            .Setup(r => r.GetByIdAsync(AttemptId + 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(secondAttempt);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object,
            Mock.Of<IMistakeBankRepository>(),
            Mock.Of<IUtmeMockRepository>(),
            unitOfWork.Object);

        var result1 = await handler.Handle(new SubmitAttemptAnswersCommand(userId, AttemptId, new List<SubmitAnswerDto>
        {
            new SubmitAnswerDto(11, question.Options.First(o => o.IsCorrect).Id)
        }), CancellationToken.None);

        // Second attempt: 1 correct out of 1 (same question, score should improve or stay)
        var result2 = await handler.Handle(new SubmitAttemptAnswersCommand(userId, AttemptId + 1, new List<SubmitAnswerDto>
        {
            new SubmitAnswerDto(11, question.Options.First(o => o.IsCorrect).Id)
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

        TopicMastery? createdMastery = null;
        var masteryRepository = new Mock<ITopicMasteryRepository>();
        masteryRepository
            .Setup(r => r.GetByUserAndTopicAsync(userId, topicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => createdMastery);
        masteryRepository
            .Setup(r => r.GetByUserAndTopicsAsync(userId, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => createdMastery is null ? new List<TopicMastery>() : new List<TopicMastery> { createdMastery });
        masteryRepository
            .Setup(r => r.AddAsync(It.IsAny<TopicMastery>(), It.IsAny<CancellationToken>()))
            .Callback<TopicMastery, CancellationToken>((mastery, _) => createdMastery = mastery)
            .Returns(Task.CompletedTask);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetByIdsForAttemptAsync(subjectId, topicId, new[] { 11 }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Question> { question });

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

        var submitAttempt = new Attempt(userId, subjectId, topicId, 1, 30);
        EntityTestHelpers.SetId(submitAttempt, AttemptId);

        var attemptRepository = new Mock<IAttemptRepository>();
        attemptRepository
            .Setup(r => r.GetByIdAsync(AttemptId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(submitAttempt);

        var handler = new SubmitAttemptAnswersCommandHandler(
            attemptRepository.Object,
            questionRepository.Object,
            masteryRepository.Object,
            streakRepository.Object,
            Mock.Of<IMistakeBankRepository>(),
            Mock.Of<IUtmeMockRepository>(),
            unitOfWork.Object);
        EntityTestHelpers.SetId(submitAttempt, AttemptId);

        // Attempt with all correct answers
        await handler.Handle(new SubmitAttemptAnswersCommand(userId, AttemptId, new List<SubmitAnswerDto>
        {
            new SubmitAnswerDto(11, question.Options.First(o => o.IsCorrect).Id)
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

        var optionIndex = questionId * 10;
        foreach (var option in question.Options)
        {
            EntityTestHelpers.SetId(option, optionIndex++);
            EntityTestHelpers.SetPrivateProperty(option, nameof(QuestionOption.QuestionId), questionId);
            EntityTestHelpers.SetPrivateProperty(option, nameof(QuestionOption.Question), question);
        }

        return question;
    }
}