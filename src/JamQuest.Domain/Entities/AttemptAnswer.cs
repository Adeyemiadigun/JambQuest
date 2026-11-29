namespace JamQuest.Domain.Entities;

public class AttemptAnswer
{
    private AttemptAnswer() { } // EF Core

    public AttemptAnswer(int questionId, int? selectedOptionId, int timeTakenSeconds)
    {
        QuestionId = questionId;
        SelectedOptionId = selectedOptionId;
        TimeTakenSeconds = timeTakenSeconds;
        IsCorrect = false; // Set by domain service when submitted
    }

    public int Id { get; private set; }
    public int AttemptId { get; private set; }
    public int QuestionId { get; private set; }
    public int? SelectedOptionId { get; private set; }
    public bool IsCorrect { get; private set; }
    public int TimeTakenSeconds { get; private set; }

    public Attempt Attempt { get; private set; } = null!;
    public Question Question { get; private set; } = null!;
    public QuestionOption? SelectedOption { get; private set; }

    public void MarkCorrect(bool isCorrect) => IsCorrect = isCorrect;
}
