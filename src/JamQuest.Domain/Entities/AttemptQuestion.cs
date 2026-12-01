namespace JamQuest.Domain.Entities;

public class AttemptQuestion
{
    private AttemptQuestion() { } // EF Core

    public AttemptQuestion(int attemptId, int questionId, int orderIndex)
    {
        if (attemptId < 0) throw new ArgumentOutOfRangeException(nameof(attemptId));
        if (questionId <= 0) throw new ArgumentOutOfRangeException(nameof(questionId));
        if (orderIndex < 0) throw new ArgumentOutOfRangeException(nameof(orderIndex));

        AttemptId = attemptId;
        QuestionId = questionId;
        OrderIndex = orderIndex;
    }

    public int AttemptId { get; private set; }
    public int QuestionId { get; private set; }
    public int OrderIndex { get; private set; }

    public Attempt Attempt { get; private set; } = null!;
    public Question Question { get; private set; } = null!;
}
