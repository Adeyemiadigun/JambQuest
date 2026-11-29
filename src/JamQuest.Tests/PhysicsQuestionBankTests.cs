using System.Text.Json;
using FluentAssertions;
using JamQuest.Application.DTOs;

namespace JamQuest.Tests;

public class PhysicsQuestionBankTests
{
    [Fact]
    public void PhysicsPartOneSeedFile_HasAllQuestionsAndValidAnswerKeys()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", "jamb_physics_part_1_chapters_1_to_6.json");
        var json = File.ReadAllText(path);

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var bank = JsonSerializer.Deserialize<QuestionBankImportDto>(json, options);

        bank.Should().NotBeNull();
        bank!.Chapters.Should().HaveCount(6);

        var questions = bank.Chapters.SelectMany(chapter => chapter.Questions).ToList();
        questions.Should().HaveCount(292);
        questions.Should().OnlyContain(question => question.Options.ContainsKey(question.CorrectAnswer));
        questions.Should().OnlyContain(question => question.Options.Count >= 4);
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.Question));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.ExamReference));
    }

    [Fact]
    public void PhysicsPartTwoSeedFile_HasAllQuestionsAndValidAnswerKeys()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", "jamb_physics_part_2_chapters_7_to_12.json");
        var json = File.ReadAllText(path);

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var bank = JsonSerializer.Deserialize<QuestionBankImportDto>(json, options);

        bank.Should().NotBeNull();
        bank!.Part.Should().Be(2);
        bank.Chapters.Should().HaveCount(6);
        bank.Chapters.Select(chapter => chapter.Chapter).Should().Equal(7, 8, 9, 10, 11, 12);

        var questions = bank.Chapters.SelectMany(chapter => chapter.Questions).ToList();
        questions.Should().HaveCount(266);
        questions.Should().OnlyContain(question => question.Options.ContainsKey(question.CorrectAnswer));
        questions.Should().OnlyContain(question => question.Options.Count >= 4);
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.Question));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.ExamReference));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.Explanation));
    }

    [Fact]
    public void PhysicsPartThreeSeedFile_HasAllQuestionsAndValidAnswerKeys()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", "jamb_physics_part_3_chapters_13_to_17.json");
        var json = File.ReadAllText(path);

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var bank = JsonSerializer.Deserialize<QuestionBankImportDto>(json, options);

        bank.Should().NotBeNull();
        bank!.Part.Should().Be(3);
        bank.Chapters.Should().HaveCount(5);
        bank.Chapters.Select(chapter => chapter.Chapter).Should().Equal(13, 14, 15, 16, 17);

        var questions = bank.Chapters.SelectMany(chapter => chapter.Questions).ToList();
        questions.Should().HaveCount(276);
        questions.Should().OnlyContain(question => question.Options.ContainsKey(question.CorrectAnswer));
        questions.Should().OnlyContain(question => question.Options.Count >= 4);
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.Question));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.ExamReference));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.Explanation));
    }

    [Fact]
    public void PhysicsPartFourSeedFile_HasAllQuestionsAndValidAnswerKeys()
    {
        var bank = LoadBank("jamb_physics_part_4_chapters_18_to_24.json");

        bank.Should().NotBeNull();
        bank!.Part.Should().Be(4);
        bank.Chapters.Should().HaveCount(7);
        bank.Chapters.Select(chapter => chapter.Chapter).Should().Equal(18, 19, 20, 21, 22, 23, 24);

        var questions = bank.Chapters.SelectMany(chapter => chapter.Questions).ToList();
        questions.Should().HaveCount(405);
        AssertValidQuestions(questions);
    }

    [Fact]
    public void PhysicsPartFiveSeedFile_HasAllQuestionsAndValidAnswerKeys()
    {
        var bank = LoadBank("jamb_physics_part_5_chapters_25_to_29.json");

        bank.Should().NotBeNull();
        bank!.Part.Should().Be(5);
        bank.Chapters.Should().HaveCount(5);
        bank.Chapters.Select(chapter => chapter.Chapter).Should().Equal(25, 26, 27, 28, 29);

        var questions = bank.Chapters.SelectMany(chapter => chapter.Questions).ToList();
        questions.Should().HaveCount(397);
        AssertValidQuestions(questions);
    }

    [Fact]
    public void PhysicsPartSixSeedFile_PreservesChapterAndBonusQuestions()
    {
        var bank = LoadBank("jamb_physics_part_6_chapters_30_to_32.json");

        bank.Should().NotBeNull();
        bank!.Part.Should().Be(6);
        bank.Chapters.Should().HaveCount(3);
        bank.Chapters.Select(chapter => chapter.Chapter).Should().Equal(30, 31, 32);

        var chapterQuestions = bank.Chapters.SelectMany(chapter => chapter.Questions).ToList();
        chapterQuestions.Should().HaveCount(200);

        bank.BonusSection.Should().NotBeNull();
        bank.BonusSection!.Title.Should().Be("2019 POST UTME STRUCTURED QUESTIONS");
        bank.BonusSection.Questions.Should().HaveCount(40);

        var allQuestions = chapterQuestions.Concat(bank.BonusSection.Questions).ToList();
        allQuestions.Should().HaveCount(240);
        AssertValidQuestions(allQuestions);
    }

    private static QuestionBankImportDto? LoadBank(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", fileName);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<QuestionBankImportDto>(File.ReadAllText(path), options);
    }

    private static void AssertValidQuestions(IEnumerable<QuestionBankQuestionDto> questions)
    {
        questions.Should().OnlyContain(question => question.Options.ContainsKey(question.CorrectAnswer));
        questions.Should().OnlyContain(question => question.Options.Count >= 4);
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.Question));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.ExamReference));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.Explanation));
    }
}
