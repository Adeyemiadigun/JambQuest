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
}
