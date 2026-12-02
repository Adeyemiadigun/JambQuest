using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Analytics.Commands;
using JamQuest.Application.Features.Attempts.Commands;
using JamQuest.Application.Features.Attempts.Queries;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using Moq;

namespace JamQuest.Tests;

public class AnalyticsAndAttemptsTests
{
    [Fact]
    public async Task ComputeTopicTrends_CalculatesTrueYearlyRecurrenceRateBoundedAt100Percent()
    {
        var mechanicsTopic = new Topic(1, "Mechanics", 1);
        EntityTestHelpers.SetId(mechanicsTopic, 10);

        var kinematicsTopic = new Topic(1, "Kinematics", 2);
        EntityTestHelpers.SetId(kinematicsTopic, 101);

        var frictionTopic = new Topic(1, "Friction", 3);
        EntityTestHelpers.SetId(frictionTopic, 102);

        // 2 distinct exam years (2020, 2021):
        // Kinematics appears in 2/2 years (1 q/yr) => 100% recurrence.
        // Friction appears in 1/2 years with 3 questions in 2020 => 50% recurrence (NOT 150%).
        var questions = new List<Question>
        {
            BuildQuestion(1, kinematicsTopic, "K1", 2020),
            BuildQuestion(2, kinematicsTopic, "K2", 2021),
            BuildQuestion(3, frictionTopic, "F1", 2020),
            BuildQuestion(4, frictionTopic, "F2", 2020),
            BuildQuestion(5, frictionTopic, "F3", 2020)
        };

        var questionRepo = new Mock<IQuestionRepository>();
        questionRepo.Setup(r => r.GetBySubjectIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(questions);

        List<TopicTrend>? savedTrends = null;
        var trendRepo = new Mock<ITopicTrendRepository>();
        trendRepo.Setup(r => r.DeleteBySubjectIdAsync(1, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        trendRepo.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<TopicTrend>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<TopicTrend>, CancellationToken>((t, _) => savedTrends = t.ToList())
            .Returns(Task.CompletedTask);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));
        unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = new ComputeTopicTrendsCommandHandler(questionRepo.Object, trendRepo.Object, unitOfWork.Object);

        var count = await handler.Handle(new ComputeTopicTrendsCommand(1), CancellationToken.None);

        count.Should().Be(3);
        savedTrends.Should().NotBeNull();
        savedTrends!.Where(t => t.TopicId == 101).Should().OnlyContain(t => t.RecurrenceRate == 100.0);
        savedTrends!.Single(t => t.TopicId == 102).RecurrenceRate.Should().Be(50.0);
        savedTrends!.Single(t => t.TopicId == 102).QuestionCount.Should().Be(3);
    }

    [Fact]
    public async Task StartAttempt_WhenTopicDoesNotBelongToSubject_ThrowsBusinessRuleViolation()
    {
        var subject = new Subject("Physics", "PHY", 1);
        EntityTestHelpers.SetId(subject, 1);

        var subjectRepo = new Mock<ISubjectRepository>();
        subjectRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(subject);
        subjectRepo.Setup(r => r.TopicBelongsToSubjectAsync(1, 99, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var handler = new StartAttemptCommandHandler(
            subjectRepo.Object,
            Mock.Of<IQuestionRepository>(),
            Mock.Of<IAttemptRepository>(),
            Mock.Of<IUnitOfWork>());

        var action = async () => await handler.Handle(new StartAttemptCommand(1, 1, 99, 30), CancellationToken.None);

        await action.Should().ThrowAsync<BusinessRuleViolationException>()
            .Where(ex => ex.Rule == "InvalidTopic");
    }

    [Fact]
    public async Task GetAttemptDetail_ByWrongUser_ThrowsForbidden_AndUsesPersistedIsCorrect()
    {
        var topic = new Topic(1, "Motion", 1);
        EntityTestHelpers.SetId(topic, 7);
        var question = BuildQuestion(11, topic, "Q1", 2020);
        var optionA = question.Options.First(o => o.OptionLetter == "A");
        EntityTestHelpers.SetId(optionA, 101);

        var attempt = new Attempt(1, 2, 7, 1, 30);
        EntityTestHelpers.SetId(attempt, 5);
        var answer = new AttemptAnswer(11, 101, 10);
        answer.MarkCorrect(false); // Persisted historical grading even if live optionA.IsCorrect is true
        EntityTestHelpers.SetPrivateProperty(answer, nameof(AttemptAnswer.Question), question);
        attempt.Answers.Add(answer);
        attempt.Complete(0, 10);

        var attemptRepo = new Mock<IAttemptRepository>();
        attemptRepo.Setup(r => r.GetByIdReadOnlyAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(attempt);

        var handler = new GetAttemptDetailQueryHandler(attemptRepo.Object);

        var forbidden = async () => await handler.Handle(new GetAttemptDetailQuery(999, 5), CancellationToken.None);
        await forbidden.Should().ThrowAsync<ForbiddenException>();

        var detail = await handler.Handle(new GetAttemptDetailQuery(1, 5), CancellationToken.None);
        detail.Should().NotBeNull();
        detail!.Results.Should().ContainSingle();
        detail.Results[0].IsCorrect.Should().BeFalse();
    }

    [Fact]
    public async Task GetDashboard_ReportsZeroCurrentStreakWhenStale_PreservingLongestStreak()
    {
        var staleStreak = new UserStreak(1);
        staleStreak.RecordActivity(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-5));
        staleStreak.RecordActivity(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-4));

        var streakRepo = new Mock<IUserStreakRepository>();
        streakRepo.Setup(r => r.GetByUserIdReadOnlyAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(staleStreak);

        var attemptRepo = new Mock<IAttemptRepository>();
        attemptRepo.Setup(r => r.GetUserDashboardStatsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((0, 0.0));
        attemptRepo.Setup(r => r.GetStudentMetricsAsync(1, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MetricsDto(0, 2, 0, 0.0, [], [], [], [], []));

        var masteryRepo = new Mock<ITopicMasteryRepository>();
        masteryRepo.Setup(r => r.GetByUserIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var subjectRepo = new Mock<ISubjectRepository>();
        var prerequisiteRepo = new Mock<ITopicPrerequisiteRepository>();
        prerequisiteRepo.Setup(r => r.GetWeakFoundationsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var errorTagRepo = new Mock<IAttemptErrorTagRepository>();
        errorTagRepo.Setup(r => r.GetCategoryBreakdownAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ErrorTaxonomyDto(0, false, null, []));

        var handler = new GetDashboardQueryHandler(
            streakRepo.Object,
            attemptRepo.Object,
            masteryRepo.Object,
            subjectRepo.Object,
            prerequisiteRepo.Object,
            errorTagRepo.Object);

        var dashboard = await handler.Handle(new GetDashboardQuery(1), CancellationToken.None);

        dashboard.CurrentStreak.Should().Be(0);
        dashboard.LongestStreak.Should().Be(2);
    }

    private static Question BuildQuestion(int id, Topic topic, string text, int year)
    {
        var options = new List<QuestionOption>
        {
            new("A", "Opt A", true),
            new("B", "Opt B", false)
        };
        var question = new Question(topic.Id, text, null, null, "medium", year, "JAMB", $"{year}:Q1", false, null, options);
        EntityTestHelpers.SetId(question, id);
        EntityTestHelpers.SetPrivateProperty(question, nameof(Question.Topic), topic);
        return question;
    }
}