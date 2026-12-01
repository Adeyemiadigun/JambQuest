using System.Text.Json;
using FluentAssertions;
using JamQuest.Application.DTOs;

namespace JamQuest.Tests;

public class QuestionBankImportDtoTests
{
    private const string SnakeCaseJson = """
        {
          "book": "Jamb Series Remix - Past Questions and Answers on Physics",
          "author": "Sam O. Adedara",
          "part": 1,
          "part_title": "Mechanics & Motion",
          "chapters": [
            {
              "chapter": 1,
              "title": "MEASUREMENT, DIMENSION, SCALAR AND VECTOR QUANTITIES",
              "questions": [
                {
                  "question_number": 1,
                  "exam_reference": "1978:Q9",
                  "question": "The internationally agreed system of units (SI) for physical measurement are",
                  "has_diagram": false,
                  "options": {
                    "A": "lb, ft, sec",
                    "B": "g, m, sec",
                    "C": "kg, m, sec",
                    "D": "cm, g, sec"
                  },
                  "correct_answer": "C",
                  "explanation": "The SI base units are kilogram, metre and second.",
                  "diagram_description": null,
                  "image_url": "https://cdn.example.com/questions/1978-9.png"
                }
              ]
            }
          ]
        }
        """;

    [Fact]
    public void DeserializesSnakeCaseQuestionBankJson()
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        var dto = JsonSerializer.Deserialize<QuestionBankImportDto>(SnakeCaseJson, options);

        dto.Should().NotBeNull();
        dto!.Book.Should().Be("Jamb Series Remix - Past Questions and Answers on Physics");
        dto.PartTitle.Should().Be("Mechanics & Motion");
        dto.Chapters.Should().HaveCount(1);
        dto.Chapters[0].Questions.Should().HaveCount(1);

        var question = dto.Chapters[0].Questions[0];
        question.QuestionNumber.Should().Be(1);
        question.ExamReference.Should().Be("1978:Q9");
        question.HasDiagram.Should().BeFalse();
        question.CorrectAnswer.Should().Be("C");
        question.DiagramDescription.Should().BeNull();
        question.ImageUrl.Should().Be("https://cdn.example.com/questions/1978-9.png");
        question.Options.Should().HaveCount(4);
    }
}
