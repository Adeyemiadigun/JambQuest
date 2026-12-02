namespace JamQuest.Domain.Entities;

public static class AnswerErrorCategory
{
    public const string ForgotFormula = "forgot_formula";
    public const string UnitConversionArithmetic = "unit_conversion_arithmetic";
    public const string MisreadQuestion = "misread_question";
    public const string DidNotUnderstandConcept = "did_not_understand_concept";

    public static bool IsValid(string category) =>
        category is ForgotFormula or UnitConversionArithmetic or MisreadQuestion or DidNotUnderstandConcept;
}

public class AttemptAnswerErrorTag
{
    private AttemptAnswerErrorTag() { Category = string.Empty; }

    public AttemptAnswerErrorTag(int attemptAnswerId, int userId, string category, DateTime utcNow)
    {
        if (attemptAnswerId <= 0) throw new ArgumentOutOfRangeException(nameof(attemptAnswerId));
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        if (!AnswerErrorCategory.IsValid(category)) throw new ArgumentException("Unsupported error category.", nameof(category));
        if (utcNow.Kind != DateTimeKind.Utc) throw new ArgumentException("UTC timestamp required.", nameof(utcNow));

        AttemptAnswerId = attemptAnswerId;
        UserId = userId;
        Category = category;
        TaggedAt = utcNow;
    }

    public int Id { get; private set; }
    public int AttemptAnswerId { get; private set; }
    public int UserId { get; private set; }
    public string Category { get; private set; }
    public DateTime TaggedAt { get; private set; }

    public AttemptAnswer AttemptAnswer { get; private set; } = null!;
    public User User { get; private set; } = null!;

    public void UpdateCategory(string category, DateTime utcNow)
    {
        if (!AnswerErrorCategory.IsValid(category)) throw new ArgumentException("Unsupported error category.", nameof(category));
        if (utcNow.Kind != DateTimeKind.Utc) throw new ArgumentException("UTC timestamp required.", nameof(utcNow));

        Category = category;
        TaggedAt = utcNow;
    }
}
