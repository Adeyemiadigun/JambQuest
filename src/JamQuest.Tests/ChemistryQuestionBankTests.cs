using System.Text.Json;
using FluentAssertions;
using JamQuest.Application.DTOs;

namespace JamQuest.Tests;

public class ChemistryQuestionBankTests
{
    private const string FileName = "jamb_chemistry_part_1_chapters_1_to_2.json";

    [Fact]
    public void ChemistryPartOneSeedFile_HasBothChaptersAndEveryQuestion()
    {
        var bank = LoadBank();

        bank.Should().NotBeNull();
        bank!.Part.Should().Be(1);
        bank.Chapters.Should().HaveCount(2);
        bank.Chapters.Select(chapter => chapter.Chapter).Should().Equal(1, 2);
        bank.Chapters.Select(chapter => chapter.Questions.Count).Should().Equal(54, 59);
        bank.Chapters.SelectMany(chapter => chapter.Questions).Should().HaveCount(113);
    }

    [Fact]
    public void ChemistryPartOneSeedFile_ResolvesToTheChemistrySubject()
    {
        var bank = LoadBank();

        // ImportQuestionBankCommand.ResolveSubjectCode matches on the book name; a title that omits
        // "Chemistry" would silently land these questions under another subject.
        bank!.Book.Should().ContainEquivalentOf("Chemistry");
        bank.Book.Length.Should().BeLessThanOrEqualTo(100);
    }

    [Fact]
    public void ChemistryPartOneSeedFile_HasValidAnswerKeysAndOptions()
    {
        var bank = LoadBank();
        var questions = bank!.Chapters.SelectMany(chapter => chapter.Questions).ToList();

        questions.Should().OnlyContain(question => question.Options.ContainsKey(question.CorrectAnswer));
        questions.Should().OnlyContain(question => question.Options.Count >= 4);
        questions.Should().OnlyContain(question => question.Options.Values.All(value => !string.IsNullOrWhiteSpace(value)));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.Question));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.ExamReference));
        questions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.Explanation));
    }

    [Fact]
    public void ChemistryPartOneSeedFile_NumbersQuestionsSequentiallyPerChapter()
    {
        var bank = LoadBank();

        foreach (var chapter in bank!.Chapters)
        {
            chapter.Questions.Select(question => question.QuestionNumber)
                .Should().Equal(Enumerable.Range(1, chapter.Questions.Count));
        }
    }

    [Fact]
    public void ChemistryPartOneSeedFile_DescribesEveryDiagramQuestion()
    {
        var bank = LoadBank();
        var questions = bank!.Chapters.SelectMany(chapter => chapter.Questions).ToList();

        var diagramQuestions = questions.Where(question => question.HasDiagram).ToList();

        // Three questions reference a diagram that was not delivered with the source book.
        diagramQuestions.Should().HaveCount(3);
        diagramQuestions.Should().OnlyContain(question => !string.IsNullOrWhiteSpace(question.DiagramDescription));
    }

    private static QuestionBankImportDto? LoadBank()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", FileName);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<QuestionBankImportDto>(File.ReadAllText(path), options);
    }
}
