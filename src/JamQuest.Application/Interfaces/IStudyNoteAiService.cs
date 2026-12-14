namespace JamQuest.Application.Interfaces;

/// <summary>One bank question supplied as grounding for generation/verification.</summary>
public sealed record SampleQuestion(
    string QuestionText,
    string CorrectAnswerText,
    string? Explanation,
    string? DiagramDescription);

/// <summary>
/// Mistake context for a personal note. Carries no name, email or account
/// identifiers — only learning signals, so none can reach the AI provider.
/// </summary>
public sealed record PersonalStudyContext(
    double? BestScorePercentage,
    int AttemptsInTopic,
    IReadOnlyList<string> TopErrorCategories,
    IReadOnlyList<string> RecentMissedStems,
    string? FocusText = null);

/// <summary>Everything the generator/verifier needs to draft or grade a note for one topic.</summary>
public sealed record StudyNoteGenerationContext(
    int TopicId,
    int SubjectId,
    string SubjectName,
    string TopicName,
    IReadOnlyList<string> PrerequisiteNames,
    IReadOnlyList<SampleQuestion> SampleQuestions,
    PersonalStudyContext? Personal);

/// <summary>
/// A generated draft. <see cref="PromptVersion"/> identifies the template that produced
/// it (<c>study-note-v2</c> shared, <c>study-note-personal-v2</c> personal) so callers can
/// persist exactly which template produced the draft.
/// </summary>
public sealed record GeneratedStudyNote(
    string Title,
    string Content,
    string? KeyConcepts,
    string? KeyFormulas,
    string? WorkedExample,
    string VideoSearchQuery,
    string PromptVersion);

/// <summary>One real video found by search, offered to the verifier for relevance grading.</summary>
public sealed record VideoCandidate(
    string Title,
    string Url,
    string Channel,
    int? DurationSeconds);

/// <summary>Verifier output: overall score, per-dimension breakdown, criticisms, per-video relevance.</summary>
public sealed record StudyNoteGrade(
    int Score,
    IReadOnlyDictionary<string, int> Breakdown,
    IReadOnlyList<string> Criticisms,
    IReadOnlyDictionary<string, int> VideoRelevanceByUrl);

/// <summary>
/// LLM access for study notes: the generator drafts a note from the grounding context
/// (personal variant selected internally when the context carries personal data) and the
/// verifier (a different configured model) grades a draft against the same context.
/// </summary>
public interface IStudyNoteAiService
{
    Task<GeneratedStudyNote> GenerateAsync(
        StudyNoteGenerationContext ctx,
        IReadOnlyList<string>? revisionCriticisms,
        CancellationToken ct = default);

    Task<StudyNoteGrade> GradeAsync(
        StudyNoteGenerationContext ctx,
        GeneratedStudyNote draft,
        IReadOnlyList<VideoCandidate> videos,
        CancellationToken ct = default);
}

/// <summary>
/// Real video search for study notes: returns at most 3 candidates, preferring
/// 180–1800 second videos. Never throws for a missing API key or quota/HTTP
/// errors — it returns an empty list so callers fall back to the stored search
/// query link. URL-shaped queries are rejected the same way (empty list).
/// </summary>
public interface IYoutubeSearchService
{
    Task<IReadOnlyList<VideoCandidate>> SearchAsync(string query, CancellationToken ct = default);
}
