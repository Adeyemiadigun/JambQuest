using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Questions.Queries;
using JamQuest.Application.Interfaces;
using Moq;

namespace JamQuest.Tests;

public class QuestionDeliveryTests
{
    [Fact]
    public async Task GetQuestionsForSubtopic_ReturnsPagedResultWithoutExplanationOrCorrectOption()
    {
        const int subtopicId = 7;

        var expectedPage = new PagedResult<QuestionDto>(
            [
                new QuestionDto(
                    99,
                    "Which option is correct?",
                    null,
                    null,
                    "medium",
                    2000,
                    "2000:Q1",
                    false,
                    null,
                    [
                        new QuestionOptionDto(10, "A", "Wrong"),
                        new QuestionOptionDto(11, "B", "Correct")
                    ])
            ],
            Page: 1,
            PageSize: 50,
            TotalCount: 1,
            TotalPages: 1);

        var repository = new Mock<IQuestionRepository>();
        repository
            .Setup(r => r.GetPagedBySubtopicIdAsync(subtopicId, 1, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedPage);

        var handler = new GetQuestionsForSubtopicQueryHandler(repository.Object);

        var result = await handler.Handle(new GetQuestionsForSubtopicQuery(subtopicId), CancellationToken.None);

        result.Items.Should().ContainSingle();
        result.Items[0].Explanation.Should().BeNull();
        result.Items[0].Options.Should().HaveCount(2);
        result.TotalCount.Should().Be(1);
        typeof(QuestionOptionDto).GetProperties()
            .Should().NotContain(property => property.Name == "IsCorrect");
    }
}
