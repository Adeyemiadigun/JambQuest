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
}
