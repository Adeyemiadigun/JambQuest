using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.QuestionBank.Commands;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using Moq;

namespace JamQuest.Tests;

public class QuestionBankImportTests
{
    [Fact]
    public async Task Import_KeepsRepeatedQuestionTextsWithDifferentExamReferences()
    {
        var subject = new Subject("Physics", "PHY", 1);
        var topic = new Topic(0, "CHANGE OF STATE, VAPOURS", 1);
        var subtopic = new Subtopic(0, "CHANGE OF STATE, VAPOURS", 1);
        topic.Subtopics.Add(subtopic);
        subject.Topics.Add(topic);

        var subjectRepository = new Mock<ISubjectRepository>();
        subjectRepository
            .Setup(r => r.GetByCodeAsync("PHY", It.IsAny<CancellationToken>()))
            .ReturnsAsync(subject);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetIdentitiesBySubtopicIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(() => Task.FromResult(subtopic.Questions.Select(q => (q.ExamReference, q.QuestionText)).ToList()));

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task<int>>>(),
                It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task<int>>, CancellationToken>((operation, token) => operation(token));
        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var bank = BuildBank(
            BuildQuestion(6, "1981:Q2", "A vapour is said to be saturated when"),
            BuildQuestion(24, "1998:Q22", "A vapour is said to be saturated when"),
            BuildQuestion(39, "2010:Q21", "A vapour is said to be saturated when"),
            BuildQuestion(50, "2016:Q45", "A vapour is said to be saturated when"));

        var handler = new ImportQuestionBankCommandHandler(
            subjectRepository.Object,
            questionRepository.Object,
            unitOfWork.Object);

        var firstImport = await handler.Handle(new ImportQuestionBankCommand(bank), CancellationToken.None);

        firstImport.Should().Be(4);
        subtopic.Questions.Should().HaveCount(4);

        var secondImport = await handler.Handle(new ImportQuestionBankCommand(bank), CancellationToken.None);

        secondImport.Should().Be(0);
        subtopic.Questions.Should().HaveCount(4);
    }

    [Fact]
    public async Task Import_IncludesBonusSectionAsSeparateTopic()
    {
        var subject = new Subject("Physics", "PHY", 1);

        var subjectRepository = new Mock<ISubjectRepository>();
        subjectRepository
            .Setup(r => r.GetByCodeAsync("PHY", It.IsAny<CancellationToken>()))
            .ReturnsAsync(subject);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetIdentitiesBySubtopicIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task<int>>>(),
                It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task<int>>, CancellationToken>((operation, token) => operation(token));
        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var bank = BuildBankWithBonus(
            new QuestionBankChapterDto(
                16,
                "CHANGE OF STATE, VAPOURS",
                [BuildQuestion(6, "1981:Q2", "A vapour is said to be saturated when")]),
            new QuestionBankChapterDto(
                0,
                "2019 POST UTME STRUCTURED QUESTIONS",
                [BuildQuestion(1, "2019_POST_UTME:Q1", "Which of the following is NOT a vector quantity?")]));

        var handler = new ImportQuestionBankCommandHandler(
            subjectRepository.Object,
            questionRepository.Object,
            unitOfWork.Object);

        var imported = await handler.Handle(new ImportQuestionBankCommand(bank), CancellationToken.None);

        imported.Should().Be(2);
        subject.Topics.Should().HaveCount(2);
        subject.Topics.Select(topic => topic.Name)
            .Should()
            .Contain("2019 POST UTME STRUCTURED QUESTIONS");

        var bonusTopic = subject.Topics.Single(topic => topic.Name == "2019 POST UTME STRUCTURED QUESTIONS");
        bonusTopic.Subtopics.Should().HaveCount(1);
        var bonusQuestion = bonusTopic.Subtopics.Single().Questions.Single();
        bonusQuestion.Year.Should().Be(2019);
    }

    [Fact]
    public async Task Import_PersistsQuestionImageUrl()
    {
        var subject = new Subject("Physics", "PHY", 1);

        var subjectRepository = new Mock<ISubjectRepository>();
        subjectRepository
            .Setup(r => r.GetByCodeAsync("PHY", It.IsAny<CancellationToken>()))
            .ReturnsAsync(subject);

        var questionRepository = new Mock<IQuestionRepository>();
        questionRepository
            .Setup(r => r.GetIdentitiesBySubtopicIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task<int>>>(),
                It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task<int>>, CancellationToken>((operation, token) => operation(token));
        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var imageUrl = "https://res.cloudinary.com/demo/image/upload/v1/jamquest/questions/1.png";
        var bank = BuildBank(BuildQuestion(1, "2019:Q1", "Which diagram is correct?", imageUrl));

        var handler = new ImportQuestionBankCommandHandler(
            subjectRepository.Object,
            questionRepository.Object,
            unitOfWork.Object);

        var imported = await handler.Handle(new ImportQuestionBankCommand(bank), CancellationToken.None);

        imported.Should().Be(1);
        var question = subject.Topics.Single().Subtopics.Single().Questions.Single();
        question.ImageUrl.Should().Be(imageUrl);
    }

    private static QuestionBankImportDto BuildBankWithBonus(
        QuestionBankChapterDto chapter,
        QuestionBankChapterDto bonus) => new(
        Book: "Jamb Series Remix - Past Questions and Answers on Physics",
        Author: "Sam O. Adedara",
        Part: 6,
        PartTitle: "Modern Physics & Electronics (with 2019 Post-UTME Bonus)",
        Chapters: [chapter],
        BonusSection: bonus);

    private static QuestionBankImportDto BuildBank(params QuestionBankQuestionDto[] questions) => new(
        Book: "Jamb Series Remix - Past Questions and Answers on Physics",
        Author: "Sam O. Adedara",
        Part: 3,
        PartTitle: "Thermal Physics & Gas Laws",
        Chapters: new List<QuestionBankChapterDto>
        {
            new(16, "CHANGE OF STATE, VAPOURS", questions.ToList())
        });

    private static QuestionBankQuestionDto BuildQuestion(
        int number,
        string reference,
        string text,
        string? imageUrl = null) => new(
        QuestionNumber: number,
        ExamReference: reference,
        Question: text,
        HasDiagram: false,
        Options: new Dictionary<string, string> { ["A"] = "When its vapour pressure equals the external pressure", ["B"] = "When it is heated" },
        CorrectAnswer: "A",
        Explanation: "Saturated vapour is in dynamic equilibrium with its liquid.",
        DiagramDescription: null,
        ImageUrl: imageUrl);
}
