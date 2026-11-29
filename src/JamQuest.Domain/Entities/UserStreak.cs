namespace JamQuest.Domain.Entities;

public class UserStreak
{
    private UserStreak() { } // EF Core

    public UserStreak(int userId)
    {
        UserId = userId;
        CurrentStreak = 0;
        LongestStreak = 0;
        LastActivityDate = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public int CurrentStreak { get; private set; }
    public int LongestStreak { get; private set; }
    public DateOnly? LastActivityDate { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public User User { get; private set; } = null!;

    public void RecordActivity(DateOnly activityDate)
    {
        if (LastActivityDate is not null && activityDate <= LastActivityDate.Value)
            return; // Already active today or out-of-order historical date

        var yesterday = activityDate.AddDays(-1);

        if (LastActivityDate == yesterday)
        {
            CurrentStreak += 1;
        }
        else
        {
            CurrentStreak = 1; // First activity or streak reset
        }

        if (CurrentStreak > LongestStreak)
        {
            LongestStreak = CurrentStreak;
        }

        LastActivityDate = activityDate;
        UpdatedAt = DateTime.UtcNow;
    }

    public int GetEffectiveCurrentStreak(DateOnly today)
    {
        if (LastActivityDate is null) return 0;
        return LastActivityDate.Value < today.AddDays(-1) ? 0 : CurrentStreak;
    }
}
