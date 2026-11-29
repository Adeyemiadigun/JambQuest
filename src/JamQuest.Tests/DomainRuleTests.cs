using FluentAssertions;
using JamQuest.Domain.Entities;

namespace JamQuest.Tests;

public class DomainRuleTests
{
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
    public void RefreshToken_RevocationIsIdempotentAndMarksTokenInactive()
    {
        var token = new RefreshToken(1, "hash", DateTime.UtcNow.AddDays(7));

        token.Revoke("replacement");
        var revokedAt = token.RevokedAt;
        token.Revoke("another");

        token.IsActive.Should().BeFalse();
        token.RevokedAt.Should().Be(revokedAt);
        token.ReplacedByTokenHash.Should().Be("replacement");
    }

    [Fact]
    public void User_CanBePromotedToAdmin()
    {
        var user = new User("student@example.com", "hash");

        user.SetRole("Admin");

        user.Role.Should().Be("Admin");
    }
}
