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

    // Diagram art is attached for 180 of the 282 diagram questions; the rest stay
    // text-only until their figures are cropped (see the biology diagram plan).
    public static TheoryData<string, int> ImageCounts => new()
    {
        { PartOne, 26 },
        { PartTwo, 44 },
        { PartThree, 30 },
        { PartFour, 24 },
        { PartFive, 28 },
        { PartSix, 14 },
        { PartSeven, 10 },
        { PartEight, 2 },
        { PartNine, 2 },
        { PartTen, 0 }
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

        // Every diagram question carries a text description, and the description is not
        // replaced by the delivered art: it is the fallback that keeps the question
        // answerable when the image is slow, blocked or unavailable offline.
        diagramQuestions.Should().HaveCount(diagramQuestionCount);
        diagramQuestions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.DiagramDescription));
    }

    [Theory]
    [MemberData(nameof(ImageCounts))]
    public void BiologyBank_ServesItsDiagramImagesFromCloudinary(string fileName, int imageCount)
    {
        var questions = LoadBank(fileName)!.Chapters.SelectMany(chapter => chapter.Questions).ToList();
        var withImages = questions
            .Where(question => !string.IsNullOrWhiteSpace(question.ImageUrl))
            .ToList();

        withImages.Should().HaveCount(imageCount);

        if (withImages.Count == 0)
        {
            // Part Ten's UTME papers delivered no art; OnlyContain is meaningless on an empty set.
            return;
        }

        // Only diagram questions carry art; an image on a text-only question would render a
        // block the stem never refers to.
        withImages.Should().OnlyContain(question => question.HasDiagram);

        // ADR 0003 stores the Cloudinary secure_url, so every reference must be an absolute
        // HTTPS Cloudinary address rather than a local path or a relative one.
        withImages.Should().OnlyContain(question => question.ImageUrl!.StartsWith("https://res.cloudinary.com/"));
        withImages.Should().OnlyContain(question => IsAbsoluteHttpsUrl(question.ImageUrl));

        // Two questions sharing one asset would mean a mis-mapped upload.
        withImages.Select(question => question.ImageUrl).Should().OnlyHaveUniqueItems();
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

        // 180 of the 282 diagram questions now serve Cloudinary art; the remainder keep
        // their text description until the figure is cropped.
        var withImages = questions.Where(question => !string.IsNullOrWhiteSpace(question.ImageUrl)).ToList();
        withImages.Should().HaveCount(180);
        withImages.Should().OnlyContain(question => question.HasDiagram);
        withImages.Select(question => question.ImageUrl).Should().OnlyHaveUniqueItems();
    }

    private static bool IsAbsoluteHttpsUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

    private static QuestionBankImportDto? LoadBank(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", fileName);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<QuestionBankImportDto>(File.ReadAllText(path), options);
    }
}
