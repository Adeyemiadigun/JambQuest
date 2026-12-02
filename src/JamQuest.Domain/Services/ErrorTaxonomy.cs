using JamQuest.Domain.Entities;

namespace JamQuest.Domain.Services;

public readonly record struct ErrorCategoryCount(string Category, int Count);

public readonly record struct ErrorCategoryInsight(
    string Category,
    string Label,
    string Advice,
    int Count,
    double Share);

public sealed record ErrorTaxonomyResult(
    int TotalTagged,
    bool HasSufficientData,
    ErrorCategoryInsight? Primary,
    IReadOnlyList<ErrorCategoryInsight> Categories);

/// <summary>
/// Aggregates self-reported mistake categories. A single weak spot is noise, so
/// coaching copy is only surfaced once the student has tagged enough misses.
/// Unknown categories are ignored defensively; the API rejects them on the way in.
/// </summary>
public static class ErrorTaxonomy
{
    public const int MinimumTagsForSummary = 5;

    private static readonly Dictionary<string, (string Label, string Advice)> CategoryCopy = new(StringComparer.Ordinal)
    {
        [AnswerErrorCategory.ForgotFormula] = (
            "Forgot formula",
            "Write out the key formulas for these topics before each practice session and recall them from memory."),
        [AnswerErrorCategory.UnitConversionArithmetic] = (
            "Unit conversion / arithmetic",
            "Show every unit conversion and arithmetic step, and re-check the final calculation before submitting."),
        [AnswerErrorCategory.MisreadQuestion] = (
            "Misread question",
            "Read the final line of each question twice and underline exactly what is being asked."),
        [AnswerErrorCategory.DidNotUnderstandConcept] = (
            "Did not understand concept",
            "Re-study the concept notes for these topics, then attempt 10 focused questions on the weakest one.")
    };

    public static ErrorTaxonomyResult Analyze(IEnumerable<ErrorCategoryCount> counts)
    {
        var valid = counts
            .Where(c => c.Count > 0 && CategoryCopy.ContainsKey(c.Category))
            .ToList();

        var total = valid.Sum(c => c.Count);
        var categories = valid
            .OrderByDescending(c => c.Count)
            .ThenBy(c => c.Category, StringComparer.Ordinal)
            .Select(c => new ErrorCategoryInsight(
                c.Category,
                CategoryCopy[c.Category].Label,
                CategoryCopy[c.Category].Advice,
                c.Count,
                total == 0
                    ? 0
                    : Math.Round(c.Count * 100.0 / total, 1)))
            .ToList();

        var hasSufficientData = total >= MinimumTagsForSummary;
        return new ErrorTaxonomyResult(
            total,
            hasSufficientData,
            hasSufficientData && categories.Count > 0 ? categories[0] : null,
            categories);
    }
}
