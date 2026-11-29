namespace JamQuest.Domain.Entities;

public class QuestionOption
{
    private QuestionOption() { } // EF Core

    public QuestionOption(string optionLetter, string optionText, bool isCorrect)
    {
        if (string.IsNullOrWhiteSpace(optionLetter)) throw new ArgumentException("Option letter is required.", nameof(optionLetter));
        if (string.IsNullOrWhiteSpace(optionText)) throw new ArgumentException("Option text is required.", nameof(optionText));

        OptionLetter = optionLetter.Trim().ToUpperInvariant();
        OptionText = optionText.Trim();
        IsCorrect = isCorrect;
    }

    public int Id { get; private set; }
    public int QuestionId { get; private set; }
    public string OptionLetter { get; private set; } = string.Empty;
    public string OptionText { get; private set; } = string.Empty;
    public bool IsCorrect { get; private set; }

    public Question Question { get; private set; } = null!;

    public void UpdateDetails(string optionLetter, string optionText, bool isCorrect)
    {
        OptionLetter = string.IsNullOrWhiteSpace(optionLetter) ? throw new ArgumentException("Option letter is required.", nameof(optionLetter)) : optionLetter.Trim().ToUpperInvariant();
        OptionText = string.IsNullOrWhiteSpace(optionText) ? throw new ArgumentException("Option text is required.", nameof(optionText)) : optionText.Trim();
        IsCorrect = isCorrect;
    }
}
