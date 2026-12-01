using FluentAssertions;
using JamQuest.Domain.Entities;

namespace JamQuest.Tests;

public class DomainRuleTests
{
    [Fact]
    public void MistakeBank_FirstMissAndSeparateDayProgress_ResolveAtTwoDays()
    {
        var utc = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var mistake = new MistakeBankEntry(1, 10, 7, utc);

        mistake.Status.Should().Be(MistakeStatus.Active);
        mistake.TimesMissed.Should().Be(1);

        var resolvedBySecondDate = mistake.RecordCorrect(new DateOnly(2026, 12, 1), utc);
        resolvedBySecondDate.Should().BeFalse();
        mistake.ConsecutiveCorrect.Should().Be(1);

        resolvedBySecondDate = mistake.RecordCorrect(new DateOnly(2026, 12, 1), utc.AddMinutes(10));
        resolvedBySecondDate.Should().BeFalse();
        mistake.ConsecutiveCorrect.Should().Be(1);

        resolvedBySecondDate = mistake.RecordCorrect(new DateOnly(2026, 12, 2), utc.AddDays(1));
        resolvedBySecondDate.Should().BeTrue();
        mistake.Status.Should().Be(MistakeStatus.Resolved);
        mistake.ConsecutiveCorrect.Should().Be(2);
        mistake.ResolvedAt.Should().NotBeNull();
    }

    [Fact]
    public void MistakeBank_WrongAnswerResetsAndResolvedMissReopensWithRelapse()
    {
        var utc = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var mistake = new MistakeBankEntry(1, 10, 7, utc);
        mistake.RecordCorrect(new DateOnly(2026, 12, 1), utc);
        mistake.RecordCorrect(new DateOnly(2026, 12, 2), utc.AddDays(1));

        mistake.RecordMiss(utc.AddDays(2));

        mistake.Status.Should().Be(MistakeStatus.Active);
        mistake.RelapseCount.Should().Be(1);
        mistake.ConsecutiveCorrect.Should().Be(0);
        mistake.TimesMissed.Should().Be(2);
    }

    [Fact]
    public void Attempt_AddSelectedQuestions_PreservesDistinctQuestionOrder()
    {
        var attempt = new Attempt(1, 1, null, 2, 30);

        attempt.AddSelectedQuestions([12, 11, 12]);

        attempt.SelectedQuestions.Select(q => q.QuestionId).Should().Equal(12, 11);
        attempt.SelectedQuestions.Select(q => q.OrderIndex).Should().Equal(0, 1);
    }

    [Fact]
    public void Attempt_AddSelectedQuestions_IsRejectedAfterCompletion()
    {
        var attempt = new Attempt(1, 1, null, 1, 30);
        attempt.Complete(1, 60);

        var action = () => attempt.AddSelectedQuestions([11]);

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Question_WithMoreThanOneCorrectOption_IsRejected()
    {
        var options = new List<QuestionOption>
        {
            new("A", "First", true),
            new("B", "Second", true)
        };

        var action = () => new Question(1, "Pick one", null, null, "medium", 2000, "JAMB", "2000:Q1", false, null, options);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("A question must have exactly one correct option.");
    }

    [Fact]
    public void Question_WithFewerThanTwoOptions_IsRejected()
    {
        var options = new List<QuestionOption> { new("A", "Only one", true) };

        var action = () => new Question(1, "Pick one", null, null, "medium", 2000, "JAMB", "2000:Q1", false, null, options);

        action.Should().Throw<ArgumentException>()
            .WithMessage("*at least two options*");
    }

    [Fact]
    public void Question_WithDuplicateOptionLetters_IsRejected()
    {
        var options = new List<QuestionOption>
        {
            new("A", "First", true),
            new("a", "Duplicate", false)
        };

        var action = () => new Question(1, "Pick one", null, null, "medium", 2000, "JAMB", "2000:Q1", false, null, options);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*letters must be unique*");
    }

    [Fact]
    public void Attempt_CannotBeCompletedTwice()
    {
        var attempt = new Attempt(1, 1, 1, 10, 30);
        attempt.Complete(7, 120);

        var action = () => attempt.Complete(8, 130);

        action.Should().Throw<InvalidOperationException>().WithMessage("Attempt is already completed.");
    }

    [Fact]
    public void Attempt_RejectsScoreAboveTotalQuestions()
    {
        var attempt = new Attempt(1, 1, 1, 10, 30);

        var action = () => attempt.Complete(11, 120);

        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Attempt_RejectsNegativeTimeSpent()
    {
        var attempt = new Attempt(1, 1, 1, 10, 30);

        var action = () => attempt.Complete(5, -1);

        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void RefreshToken_RevocationIsIdempotentAndMarksTokenInactive()
    {
        var token = new RefreshToken(1, "hash", DateTime.UtcNow.AddDays(7));

        token.Revoke("replacement");
        var revokedAt = token.RevokedAt;
        token.Revoke("another");

        token.IsRevoked.Should().BeTrue();
        token.IsActive.Should().BeFalse();
        token.RevokedAt.Should().Be(revokedAt);
        token.ReplacedByTokenHash.Should().Be("replacement");
    }

    [Fact]
    public void User_CanBePromotedToAdmin_AndRejectsUnknownRoles()
    {
        var user = new User("student@example.com", "hash");

        user.SetRole("Admin");
        user.Role.Should().Be(UserRoles.Admin);

        var invalid = () => user.SetRole("SuperRoot");
        invalid.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void UserStreak_DayOneActivity_SetsCurrentAndLongestStreakToOne()
    {
        var today = new DateOnly(2026, 11, 29);
        var streak = new UserStreak(1);

        streak.RecordActivity(today);

        streak.CurrentStreak.Should().Be(1);
        streak.LongestStreak.Should().Be(1);
        streak.LastActivityDate.Should().Be(today);
        streak.GetEffectiveCurrentStreak(today).Should().Be(1);
    }

    [Fact]
    public void UserStreak_ConsecutiveDaysIncrement_GapResets_PastDateIgnored_AndStaleReturnsZero()
    {
        var day1 = new DateOnly(2026, 11, 25);
        var day2 = new DateOnly(2026, 11, 26);
        var day5 = new DateOnly(2026, 11, 29);
        var streak = new UserStreak(1);

        streak.RecordActivity(day1);
        streak.RecordActivity(day2);
        streak.RecordActivity(day2); // Same day idempotent
        streak.RecordActivity(day1); // Past date ignored

        streak.CurrentStreak.Should().Be(2);
        streak.LongestStreak.Should().Be(2);
        streak.GetEffectiveCurrentStreak(day5).Should().Be(0); // Stale after 3-day gap

        streak.RecordActivity(day5);
        streak.CurrentStreak.Should().Be(1);
        streak.LongestStreak.Should().Be(2);
    }

    [Fact]
    public void TopicMastery_MastersAtSixtyPercentThreshold()
    {
        var mastery = new TopicMastery(1, 1);

        mastery.UpdateMastery(59);
        mastery.IsMastered.Should().BeFalse();
        mastery.MasteredAt.Should().BeNull();

        mastery.UpdateMastery(60);
        mastery.IsMastered.Should().BeTrue();
        mastery.MasteredAt.Should().NotBeNull();
        mastery.Attempts.Should().Be(2);
    }

    [Fact]
    public void QuestionReport_RejectsUnsupportedReason()
    {
        var action = () => new QuestionReport(1, 1, "arbitrary_reason", null);

        action.Should().Throw<ArgumentException>();
    }
}
