namespace JamQuest.Domain.Entities;

public class QuestionModelInstance
{
    private QuestionModelInstance() { } // EF Core

    public QuestionModelInstance(int questionModelId, int questionId, int examYear, string variationType)
    {
        if (string.IsNullOrWhiteSpace(variationType)) throw new ArgumentException("Variation type is required.", nameof(variationType));

        QuestionModelId = questionModelId;
        QuestionId = questionId;
        ExamYear = examYear;
        VariationType = variationType.Trim(); // exact | numbers | diagram | reworded
    }

    public int Id { get; private set; }
    public int QuestionModelId { get; private set; }
    public int QuestionId { get; private set; }
    public int ExamYear { get; private set; }
    public string VariationType { get; private set; } = string.Empty;

    public QuestionModel Model { get; private set; } = null!;
    public Question Question { get; private set; } = null!;
}
