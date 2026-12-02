using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Attempts.Commands;
using JamQuest.Application.Features.Reports.Queries;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using Moq;

namespace JamQuest.Tests;

public class AuditFixesTests
{
    [Fact]
    public void StudyRecommendationPolicy_IdentifiesWeakTopicsAndComputesPriority()
    {
        StudyRecommendationPolicy.IsWeakTopic(59.9).Should().BeTrue();
        StudyRecommendationPolicy.IsWeakTopic(60.0).Should().BeFalse();

        var priority = StudyRecommendationPolicy.CalculateStudyPriority(
            masteryScore: 40,
            recurrenceRate: 0.8,
            yearsSinceLastAppearance: 10); // capped at 5 -> overdueWeight = 1.5
        priority.Should().Be(72.0);

        StudyRecommendationPolicy.GetTopicStudyAdvice("Kinematics", 45)
            .Should().StartWith("Focus on Kinematics:");
        StudyRecommendationPolicy.GetTopicStudyAdvice("Kinematics", 75)
            .Should().StartWith("Review Kinematics:");

        StudyRecommendationPolicy.GetSkillPracticeAction("Diagram Reading", 50)
            .Should().Contain("graph interpretation");
        StudyRecommendationPolicy.GetSkillPracticeAction("Calculations / Numbers", 50)
            .Should().Contain("timed calculations");
        StudyRecommendationPolicy.GetSkillPracticeAction("Theory / Definitions", 80)
            .Should().StartWith("Maintain theory / definitions");
    }

    [Theory]
    [InlineData("none", "held steady")]
    [InlineData("mild", "dipped slightly")]
    [InlineData("moderate", "dropped noticeably")]
    [InlineData("severe", "collapsed")]
    [InlineData("unknown", "Not enough timed answers")]
    public void UtmeMockScoring_GetFatigueDiagnosis_MapsEveryLevel(string level, string expectedSnippet)
    {
        UtmeMockScoring.GetFatigueDiagnosis(level).Should().Contain(expectedSnippet);
    }

    [Fact]
    public async Task GetOpenQuestionReportsQuery_ClampsPaginationAndComputesTotalPages()
    {
        var reportRepo = new Mock<IQuestionReportRepository>();
        reportRepo
            .Setup(r => r.GetOpenReportsAsync(1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<QuestionReport>(), 250));

        var handler = new GetOpenQuestionReportsQueryHandler(reportRepo.Object);
        var result = await handler.Handle(new GetOpenQuestionReportsQuery(Page: -3, PageSize: 500), CancellationToken.None);

        result.Page.Should().Be(1);
        result.PageSize.Should().Be(100);
        result.TotalCount.Should().Be(250);
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task StartAttemptCommandHandler_UsesConfiguredPracticeSettingsDefaultQuestionCount()
    {
        var subject = new Subject("Physics", "PHY", 1);
        EntityTestHelpers.SetId(subject, 1);

        var subjectRepo = new Mock<ISubjectRepository>();
        subjectRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(subject);

        var questionRepo = new Mock<IQuestionRepository>();
        questionRepo
            .Setup(r => r.GetPoolAvailabilityAsync(1, 1, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QuestionPoolAvailabilityDto(1, null, 50, 0, 50, true));
        questionRepo
            .Setup(r => r.SelectIdsForAttemptAsync(1, 1, null, true, 35, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(1, 35).ToList());

        var attemptRepo = new Mock<IAttemptRepository>();
        attemptRepo
            .Setup(r => r.AddAsync(It.IsAny<Attempt>(), It.IsAny<CancellationToken>()))
            .Callback<Attempt, CancellationToken>((a, _) => EntityTestHelpers.SetId(a, 99))
            .Returns(Task.CompletedTask);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<Attempt>>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task<Attempt>> op, CancellationToken ct) => op(ct));

        var practiceSettings = new Mock<IPracticeSettings>();
        practiceSettings.SetupGet(s => s.DefaultQuestionCount).Returns(35);

        var handler = new StartAttemptCommandHandler(
            subjectRepo.Object,
            questionRepo.Object,
            attemptRepo.Object,
            unitOfWork.Object,
            practiceSettings.Object);

        var response = await handler.Handle(new StartAttemptCommand(1, 1, null, 30), CancellationToken.None);

        response.AttemptId.Should().Be(99);
        response.TotalQuestions.Should().Be(35);
        questionRepo.Verify(
            r => r.SelectIdsForAttemptAsync(1, 1, null, true, 35, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
