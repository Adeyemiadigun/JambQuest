namespace JamQuest.Domain.Entities;

public class UserStreak
{
    private UserStreak() { } // EF Core

    public UserStreak(int userId)
    {
        UserId = userId;
        CurrentStreak = 0;
        LongestStreak = 0;
        LastActivityDate = DateOnly.FromDateTime(DateTime.UtcNow);
        UpdatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public int UserId { get; private set; }
    public int CurrentStreak { get; private set; }
    public int LongestStreak { get; private set; }
    public DateOnly LastActivityDate { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public User User { get; private set; } = null!;

    public void RecordActivity(DateOnly activityDate)
    {
        if (LastActivityDate == activityDate) return; // Already active today

        var yesterday = activityDate.AddDays(-1);

        if (LastActivityDate == yesterday)
        {
            CurrentStreak += 1;
        }
        else
        {
            CurrentStreak = 1; // Streak broken, reset
        }

        if (CurrentStreak > LongestStreak)
        {
            LongestStreak = CurrentStreak;
        }

        LastActivityDate = activityDate;
        UpdatedAt = DateTime.UtcNow;
    }
}
