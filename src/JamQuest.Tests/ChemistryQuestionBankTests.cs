using System.Text.Json;
using FluentAssertions;
using JamQuest.Application.DTOs;

namespace JamQuest.Tests;

public class ChemistryQuestionBankTests
{
    private const string PartOne = "jamb_chemistry_part_1_chapters_1_to_2.json";
    private const string PartTwo = "jamb_chemistry_part_2_chapters_3_to_5.json";
    private const string PartThree = "jamb_chemistry_part_3_chapters_6_to_8.json";

    public static TheoryData<string, int, int[], int[], int> Banks => new()
    {
        { PartOne, 1, [1, 2], [54, 59], 3 },
        { PartTwo, 2, [3, 4, 5], [82, 56, 139], 24 },
        { PartThree, 3, [6, 7, 8], [60, 150, 74], 22 }
    };

    public static TheoryData<string, int> DiagramCounts => new()
    {
        { PartOne, 3 },
        { PartTwo, 24 },
        { PartThree, 22 }
    };

    [Theory]
    [MemberData(nameof(Banks))]
    public void ChemistryBank_HasItsChaptersAndEveryQuestion(
        string fileName,
        int part,
        int[] chapterNumbers,
        int[] chapterQuestionCounts,
        int diagramQuestionCount)
    {
        var bank = LoadBank(fileName);

        bank.Should().NotBeNull();
        bank!.Part.Should().Be(part);
        bank.Chapters.Select(chapter => chapter.Chapter).Should().Equal(chapterNumbers);
        bank.Chapters.Select(chapter => chapter.Questions.Count).Should().Equal(chapterQuestionCounts);
        bank.Chapters.SelectMany(chapter => chapter.Questions).Should().HaveCount(chapterQuestionCounts.Sum());
        bank.Chapters.SelectMany(chapter => chapter.Questions).Count(question => question.HasDiagram)
            .Should().Be(diagramQuestionCount);
    }

    [Theory]
    [InlineData(PartOne)]
    [InlineData(PartTwo)]
    [InlineData(PartThree)]
    public void ChemistryBank_ResolvesToTheChemistrySubject(string fileName)
    {
        var bank = LoadBank(fileName);

        // ImportQuestionBankCommand.ResolveSubjectCode matches on the book name; a title that omits
        // "Chemistry" would silently land these questions under another subject.
        bank!.Book.Should().ContainEquivalentOf("Chemistry");
        bank.Book.Length.Should().BeLessThanOrEqualTo(100);
    }

    [Theory]
    [InlineData(PartOne)]
    [InlineData(PartTwo)]
    [InlineData(PartThree)]
    public void ChemistryBank_HasValidAnswerKeysAndOptions(string fileName)
    {
        var questions = LoadBank(fileName)!.Chapters.SelectMany(chapter => chapter.Questions).ToList();

        questions.Should().OnlyContain(question => question.Options.ContainsKey(question.CorrectAnswer));
        questions.Should().OnlyContain(question => question.Options.Count >= 4);
        questions.Should().OnlyContain(question => question.Options.Values.All(value => !string.IsNullOrWhiteSpace(value)));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.Question));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.ExamReference));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.Explanation));
    }

    [Theory]
    [InlineData(PartOne)]
    [InlineData(PartTwo)]
    [InlineData(PartThree)]
    public void ChemistryBank_NumbersQuestionsSequentiallyPerChapter(string fileName)
    {
        foreach (var chapter in LoadBank(fileName)!.Chapters)
        {
            chapter.Questions.Select(question => question.QuestionNumber)
                .Should().Equal(Enumerable.Range(1, chapter.Questions.Count));
        }
    }

    [Theory]
    [MemberData(nameof(DiagramCounts))]
    public void ChemistryBank_DescribesEveryDiagramQuestion(string fileName, int diagramQuestionCount)
    {
        var diagramQuestions = LoadBank(fileName)!.Chapters
            .SelectMany(chapter => chapter.Questions)
            .Where(question => question.HasDiagram)
            .ToList();

        // The source book's diagrams were never digitised, so each one carries a text description.
        diagramQuestions.Should().HaveCount(diagramQuestionCount);
        diagramQuestions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.DiagramDescription));
        diagramQuestions.Should().OnlyContain(question => question.ImageUrl == null);
    }

    [Fact]
    public void ChemistryBanks_CoverTheWholeDeliveredChemistrySet()
    {
        var questions = new[] { PartOne, PartTwo, PartThree }
            .SelectMany(fileName => LoadBank(fileName)!.Chapters)
            .SelectMany(chapter => chapter.Questions)
            .ToList();

        questions.Should().HaveCount(674);
        questions.Where(question => question.HasDiagram).Should().HaveCount(49);
    }

    private static QuestionBankImportDto? LoadBank(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", fileName);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<QuestionBankImportDto>(File.ReadAllText(path), options);
    }
}
