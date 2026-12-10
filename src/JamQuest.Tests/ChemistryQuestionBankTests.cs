using System.Text.Json;
using FluentAssertions;
using JamQuest.Application.DTOs;

namespace JamQuest.Tests;

public class ChemistryQuestionBankTests
{
    private const string PartOne = "jamb_chemistry_part_1_chapters_1_to_2.json";
    private const string PartTwo = "jamb_chemistry_part_2_chapters_3_to_5.json";
    private const string PartThree = "jamb_chemistry_part_3_chapters_6_to_8.json";
    private const string PartFour = "jamb_chemistry_part_4_chapters_9_to_12.json";
    private const string PartFive = "jamb_chemistry_part_5_chapters_13_to_17.json";
    private const string PartSix = "jamb_chemistry_part_6_chapter_18.json";
    private const string PartSeven = "jamb_chemistry_part_7_chapter_19.json";
    private const string PartEight = "jamb_chemistry_part_8_utme_2016_to_2019.json";

    public static TheoryData<string, int, int[], int[], int> Banks => new()
    {
        { PartOne, 1, [1, 2], [54, 59], 3 },
        { PartTwo, 2, [3, 4, 5], [82, 56, 139], 24 },
        { PartThree, 3, [6, 7, 8], [60, 150, 74], 22 },
        { PartFour, 4, [9, 10, 11, 12], [81, 77, 89, 71], 17 },
        { PartFive, 5, [13, 14, 15, 16, 17], [33, 58, 19, 76, 112], 25 },
        { PartSix, 6, [18], [152], 0 },
        { PartSeven, 7, [19], [371], 64 },
        // Part Eight's synthetic UTME chapters also start at 19; the importer keys topics by
        // title (not chapter number), so the duplicate number is bookkeeping only.
        { PartEight, 8, [19, 20, 21, 22], [40, 40, 40, 40], 0 }
    };

    public static TheoryData<string, int> DiagramCounts => new()
    {
        { PartOne, 3 },
        { PartTwo, 24 },
        { PartThree, 22 },
        { PartFour, 17 },
        { PartFive, 25 },
        { PartSix, 0 },
        { PartSeven, 64 },
        { PartEight, 0 }
    };

    public static TheoryData<string> BankFiles => new()
    {
        PartOne, PartTwo, PartThree, PartFour, PartFive, PartSix, PartSeven, PartEight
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
    [MemberData(nameof(BankFiles))]
    public void ChemistryBank_ResolvesToTheChemistrySubject(string fileName)
    {
        var bank = LoadBank(fileName);

        // ImportQuestionBankCommand.ResolveSubjectCode matches on the book name; a title that omits
        // "Chemistry" would silently land these questions under another subject.
        bank!.Book.Should().ContainEquivalentOf("Chemistry");
        bank.Book.Length.Should().BeLessThanOrEqualTo(100);
    }

    [Theory]
    [MemberData(nameof(BankFiles))]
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
    [MemberData(nameof(BankFiles))]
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

        // Parts 6 and 8 ship no diagram questions at all; OnlyContain would fail on an empty set.
        if (diagramQuestions.Count == 0)
        {
            return;
        }

        diagramQuestions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.DiagramDescription));
        diagramQuestions.Should().OnlyContain(question => question.ImageUrl == null);
    }

    [Fact]
    public void ChemistryBanks_CoverTheWholeDeliveredChemistrySet()
    {
        var questions = new[] { PartOne, PartTwo, PartThree, PartFour, PartFive, PartSix, PartSeven, PartEight }
            .SelectMany(fileName => LoadBank(fileName)!.Chapters)
            .SelectMany(chapter => chapter.Questions)
            .ToList();

        questions.Should().HaveCount(1973);
        questions.Where(question => question.HasDiagram).Should().HaveCount(155);
        questions.Where(question => question.HasDiagram)
            .Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.DiagramDescription));
    }

    private static QuestionBankImportDto? LoadBank(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", fileName);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<QuestionBankImportDto>(File.ReadAllText(path), options);
    }
}
