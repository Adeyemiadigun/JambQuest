using FluentAssertions;
using JamQuest.Application.Features.Analytics.Commands;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using Moq;

namespace JamQuest.Tests;

public class ComputeQuestionModelsCommandTests
{
    [Fact]
    public async Task Compute_ClustersSimilarQuestionsAcrossYears_ScopedToSubject()
    {
        var topic = new Topic(1, "Motion", 1);
        EntityTestHelpers.SetId(topic, 3);

        var subtopic = new Subtopic(topic.Id, "Kinematics", 1);
        EntityTestHelpers.SetId(subtopic, 4);
        EntityTestHelpers.SetPrivateProperty(subtopic, nameof(Subtopic.Topic), topic);

        var first = BuildQuestion(11, subtopic, "A body moves at 20 m/s for 5 s. Find the distance.", 2000);
        var second = BuildQuestion(12, subtopic, "A body moves at 25 m/s for 5 s. Find the distance.", 2004);
        var unrelated = BuildQuestion(13, subtopic, "Define entropy in thermodynamics.", 2008);

        var questions = new Mock<IQuestionRepository>();
        questions
            .Setup(r => r.GetBySubjectIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Question> { first, second, unrelated });

        var embeddings = new Mock<IAiEmbeddingService>();
        embeddings
            .Setup(s => s.GenerateEmbeddingsBatchAsync(
                It.IsAny<IEnumerable<(int id, string text)>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, float[]>
            {
                [0] = [1f, 0f],
                [1] = [0.99f, 0.01f],
                [2] = [0f, 1f]
            });
        embeddings
            .Setup(s => s.CosineSimilarity(It.IsAny<float[]>(), It.IsAny<float[]>()))
            .Returns((float[] a, float[] b) => Cosine(a, b));

        List<QuestionModel>? addedModels = null;
        var modelRepository = new Mock<IQuestionModelRepository>();
        modelRepository
            .Setup(r => r.DeleteBySubjectIdAsync(1, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        modelRepository
            .Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<QuestionModel>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<QuestionModel>, CancellationToken>((models, _) => addedModels = models.ToList())
            .Returns(Task.CompletedTask);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));
        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new ComputeQuestionModelsCommandHandler(
            questions.Object,
            modelRepository.Object,
            embeddings.Object,
            unitOfWork.Object);

        var computed = await handler.Handle(new ComputeQuestionModelsCommand(1), CancellationToken.None);

        computed.Should().Be(1);
        addedModels.Should().NotBeNull();
        addedModels!.Should().ContainSingle();

        var model = addedModels[0];
        model.SubjectId.Should().Be(1);
        model.TotalOccurrences.Should().Be(2);
        model.FirstYearSeen.Should().Be(2000);
        model.LastYearSeen.Should().Be(2004);
        model.AvgYearsBetween.Should().Be(4);
        model.DifficultyProfile.Should().Contain("medium");
        model.Instances.Should().HaveCount(2);
        model.Instances.Single(instance => instance.QuestionId == first.Id).VariationType.Should().Be("exact");
        model.Instances.Single(instance => instance.QuestionId == second.Id).VariationType.Should().Be("numbers");

        modelRepository.Verify(r => r.DeleteBySubjectIdAsync(1, It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Question BuildQuestion(int id, Subtopic subtopic, string text, int year)
    {
        var correct = new QuestionOption("A", "Correct", true);
        var wrong = new QuestionOption("B", "Wrong", false);
        var question = new Question(
            subtopic.Id,
            text,
            null,
            null,
            "medium",
            year,
            "JAMB",
            $"{year}:Q1",
            false,
            null,
            new[] { correct, wrong });

        EntityTestHelpers.SetId(question, id);
        EntityTestHelpers.SetPrivateProperty(question, nameof(Question.Subtopic), subtopic);
        return question;
    }

    private static double Cosine(float[] a, float[] b)
    {
        var dot = 0.0;
        var normA = 0.0;
        var normB = 0.0;
        for (var index = 0; index < a.Length; index++)
        {
            dot += a[index] * b[index];
            normA += a[index] * a[index];
            normB += b[index] * b[index];
        }

        return normA == 0 || normB == 0 ? 0 : dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
    }
}
