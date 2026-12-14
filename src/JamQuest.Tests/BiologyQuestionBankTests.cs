using System.Text.Json;
using FluentAssertions;
using JamQuest.Application.DTOs;

namespace JamQuest.Tests;

public class BiologyQuestionBankTests
{
    private const string PartOne = "jamb_biology_part_1_chapters_1_to_4.json";
    private const string PartTwo = "jamb_biology_part_2_chapters_5_to_9.json";
    private const string PartThree = "jamb_biology_part_3_chapters_10_to_12.json";
    private const string PartFour = "jamb_biology_part_4_chapters_13_to_15.json";
    private const string PartFive = "jamb_biology_part_5_chapters_16_to_18.json";
    private const string PartSix = "jamb_biology_part_6_chapter_19.json";
    private const string PartSeven = "jamb_biology_part_7_chapters_20_to_22.json";
    private const string PartEight = "jamb_biology_part_8_chapter_23.json";
    private const string PartNine = "jamb_biology_part_9_chapter_24.json";
    private const string PartTen = "jamb_biology_part_10_utme_2016_2017_2019.json";

    public static TheoryData<string, int, int[], int[], int> Banks => new()
    {
        { PartOne, 1, [1, 2, 3, 4], [51, 20, 57, 45], 34 },
        { PartTwo, 2, [5, 6, 7, 8, 9], [63, 51, 62, 55, 35], 64 },
        { PartThree, 3, [10, 11, 12], [95, 77, 56], 33 },
        { PartFour, 4, [13, 14, 15], [82, 67, 53], 32 },
        { PartFive, 5, [16, 17, 18], [110, 49, 42], 49 },
        { PartSix, 6, [19], [84], 16 },
        { PartSeven, 7, [20, 21, 22], [57, 54, 90], 16 },
        { PartEight, 8, [23], [151], 18 },
        { PartNine, 9, [24], [185], 12 },
        // Part Ten's synthetic UTME chapters continue after chapter 24; the importer keys
        // topics by title (not chapter number), so the numbering is bookkeeping only.
        { PartTen, 10, [25, 26, 27], [50, 40, 40], 8 }
    };

    public static TheoryData<string, int> DiagramCounts => new()
    {
        { PartOne, 34 },
        { PartTwo, 64 },
        { PartThree, 33 },
        { PartFour, 32 },
        { PartFive, 49 },
        { PartSix, 16 },
        { PartSeven, 16 },
        { PartEight, 18 },
        { PartNine, 12 },
        { PartTen, 8 }
    };

    public static TheoryData<string> BankFiles => new()
    {
        PartOne, PartTwo, PartThree, PartFour, PartFive,
        PartSix, PartSeven, PartEight, PartNine, PartTen
    };

    [Theory]
    [MemberData(nameof(Banks))]
    public void BiologyBank_HasItsChaptersAndEveryQuestion(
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
    public void BiologyBank_ResolvesToTheBiologySubject(string fileName)
    {
        var bank = LoadBank(fileName);

        // ImportQuestionBankCommand.ResolveSubjectCode matches on the book name; a title that omits
        // "Biology" would silently land these questions under another subject.
        bank!.Book.Should().ContainEquivalentOf("Biology");
        bank.Book.Length.Should().BeLessThanOrEqualTo(100);
    }

    [Theory]
    [MemberData(nameof(BankFiles))]
    public void BiologyBank_HasValidAnswerKeysAndOptions(string fileName)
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
    public void BiologyBank_NumbersQuestionsSequentiallyPerChapter(string fileName)
    {
        foreach (var chapter in LoadBank(fileName)!.Chapters)
        {
            chapter.Questions.Select(question => question.QuestionNumber)
                .Should().Equal(Enumerable.Range(1, chapter.Questions.Count));
        }
    }

    [Theory]
    [MemberData(nameof(DiagramCounts))]
    public void BiologyBank_DescribesEveryDiagramQuestion(string fileName, int diagramQuestionCount)
    {
        var diagramQuestions = LoadBank(fileName)!.Chapters
            .SelectMany(chapter => chapter.Questions)
            .Where(question => question.HasDiagram)
            .ToList();

        // Every diagram question in this delivery carries a text description and no image;
        // the description is what keeps the question answerable until/unless diagram art
        // is attached in a follow-up (the Chemistry pattern).
        diagramQuestions.Should().HaveCount(diagramQuestionCount);
        diagramQuestions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.DiagramDescription));
        diagramQuestions.Should().OnlyContain(question => string.IsNullOrWhiteSpace(question.ImageUrl));
    }

    [Fact]
    public void BiologyBanks_CoverTheWholeDeliveredBiologySet()
    {
        var questions = new[]
            {
                PartOne, PartTwo, PartThree, PartFour, PartFive,
                PartSix, PartSeven, PartEight, PartNine, PartTen
            }
            .SelectMany(fileName => LoadBank(fileName)!.Chapters)
            .SelectMany(chapter => chapter.Questions)
            .ToList();

        questions.Should().HaveCount(1821);
        questions.Where(question => question.HasDiagram).Should().HaveCount(282);
        questions.Where(question => question.HasDiagram)
            .Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.DiagramDescription));
        questions.Should().OnlyContain(question => string.IsNullOrWhiteSpace(question.ImageUrl));
    }

    private static QuestionBankImportDto? LoadBank(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", fileName);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<QuestionBankImportDto>(File.ReadAllText(path), options);
    }
}
