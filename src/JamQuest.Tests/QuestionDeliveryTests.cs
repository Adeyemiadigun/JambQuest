using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Questions.Queries;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using Moq;

namespace JamQuest.Tests;

public class QuestionDeliveryTests
{
    [Fact]
    public async Task GetQuestionsForSubtopic_DoesNotLeakExplanationOrCorrectOption()
    {
        var subtopic = new Subtopic(1, "Motion", 1);
        EntityTestHelpers.SetId(subtopic, 7);

        var wrongOption = new QuestionOption("A", "Wrong", false);
        var correctOption = new QuestionOption("B", "Correct", true);
        EntityTestHelpers.SetId(wrongOption, 10);
        EntityTestHelpers.SetId(correctOption, 11);

        var question = new Question(
            subtopic.Id,
            "Which option is correct?",
            "This explanation reveals that B is correct.",
            null,
            "medium",
            2000,
            "JAMB",
            "2000:Q1",
            false,
            null,
            new[] { wrongOption, correctOption });
        EntityTestHelpers.SetId(question, 99);
        EntityTestHelpers.SetPrivateProperty(question, nameof(Question.Subtopic), subtopic);

        var repository = new Mock<IQuestionRepository>();
        repository
            .Setup(r => r.GetBySubtopicIdAsync(subtopic.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Question> { question });

        var handler = new GetQuestionsForSubtopicQueryHandler(repository.Object);

        var result = await handler.Handle(new GetQuestionsForSubtopicQuery(subtopic.Id), CancellationToken.None);

        result.Should().ContainSingle();
        result[0].Explanation.Should().BeNull();
        result[0].Options.Should().HaveCount(2);
        typeof(QuestionOptionDto).GetProperties()
            .Should().NotContain(property => property.Name == "IsCorrect");
    }
}
