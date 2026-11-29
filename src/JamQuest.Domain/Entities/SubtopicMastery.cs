namespace JamQuest.Domain.Entities;

public class SubtopicMastery
{
    private SubtopicMastery() { } // EF Core

    public SubtopicMastery(int userId, int subtopicId)
    {
        UserId = userId;
        SubtopicId = subtopicId;
        BestScore = 0;
        Attempts = 0;
        MasteredAt = null;
    }

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public int SubtopicId { get; private set; }
    public int BestScore { get; private set; } // Percentage (0-100)
    public int Attempts { get; private set; }
    public DateTime? MasteredAt { get; private set; } // Set when BestScore >= 60

    public User User { get; private set; } = null!;
    public Subtopic Subtopic { get; private set; } = null!;

    public bool IsMastered => BestScore >= 60;

    public void UpdateMastery(int newScorePercentage)
    {
        if (newScorePercentage < 0 || newScorePercentage > 100)
            throw new ArgumentOutOfRangeException(nameof(newScorePercentage), "Score must be between 0 and 100.");

        Attempts += 1;

        if (newScorePercentage > BestScore)
        {
            BestScore = newScorePercentage;
            if (newScorePercentage >= 60 && MasteredAt is null)
            {
                MasteredAt = DateTime.UtcNow;
            }
        }
    }
}
