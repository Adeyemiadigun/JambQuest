using System.Net.Http;
using System.Text.Json;
using JamQuest.Application.Options;

namespace JamQuest.Application.Features.StudyNotes.Commands;

public record ProcessStudyNoteGenerationJobCommand(Guid JobId) : IRequest<ProcessStudyNoteGenerationResult>;

public record ProcessStudyNoteGenerationResult(Guid JobId, string FinalStatus, int? FinalScore, int Attempts);

/// <summary>
/// The generation pipeline for one queued job: build the grounding context, generate
/// a draft, search YouTube for real videos, grade with the verifier, revise once on
/// criticisms when below threshold, then route by grade — shared notes publish /
/// queue for review / stay draft, personal notes complete or fail. The job ends
/// <c>completed</c> whenever routing finished (even when a personal note fails its
/// quality threshold) and <c>failed</c> only on provider/processing errors, with a
/// sanitized user-safe message persisted (never the raw provider error).
/// </summary>
public class ProcessStudyNoteGenerationJobCommandHandler(
    IStudyNoteGenerationJobRepository generationJobRepository,
    IStudyNoteRepository studyNoteRepository,
    IStudentStudyNoteRepository studentStudyNoteRepository,
    IStudyNoteAiService studyNoteAiService,
    IYoutubeSearchService youtubeSearchService,
    AiStudyNotesOptions options,
    IUnitOfWork unitOfWork,
    ILogger<ProcessStudyNoteGenerationJobCommandHandler> logger) : IRequestHandler<ProcessStudyNoteGenerationJobCommand, ProcessStudyNoteGenerationResult>
{
    // Provider exceptions can embed raw response bodies; only this generic text is
    // ever persisted to the job/note. Full detail is logged (exception object
    // only, never persisted) via the injected logger.
    private const string UserSafeError = "AI generation failed. Please try again later.";

    // Persisted on the job (not the note) when a manual edit landed after the job
    // was queued, so the graded draft is not applied over it.
    private const string SupersededByManualEditError = "Superseded by a manual edit made after this job was queued.";

    // StudyNote length limits: overlong output is a failed generation, never truncated.
    private const int MaxTitleLength = 200;
    private const int MaxContentLength = 10_000;
    private const int MaxKeyConceptsLength = 4_000;
    private const int MaxKeyFormulasLength = 2_000;
    private const int MaxWorkedExampleLength = 4_000;

    private const int MinPrimaryVideoRelevance = 60;
    private const int MaxAttempts = 2;

    // AiGradeBreakdownJson column limit (varchar(2000)): criticisms are dropped
    // from the end until the serialized breakdown fits.
    private const int MaxBreakdownJsonLength = 2000;

    private static readonly JsonSerializerOptions SuggestedVideosJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<ProcessStudyNoteGenerationResult> Handle(ProcessStudyNoteGenerationJobCommand command, CancellationToken ct)
    {
        var job = await generationJobRepository.GetTrackedByIdAsync(command.JobId, ct)
            ?? throw new EntityNotFoundException("StudyNoteGenerationJob", command.JobId);

        // Idempotent: only a queued job is processed; anything else is a no-op.
        if (job.Status != StudyNoteJobStatus.Queued)
            return ToResult(job);

        job.MarkRunning(DateTime.UtcNow);
        await unitOfWork.CommitAsync(ct);

        // Fail fast: generation must never run while the feature is disabled or
        // unconfigured (e.g. a job enqueued before the feature was turned off).
        if (!options.IsConfigured)
        {
            logger.LogWarning(
                "Study-note generation job {JobId} ({Kind}, topic {TopicId}) cannot run: AI study notes are not configured.",
                job.Id, job.Kind, job.TopicId);
            var failedAtUtc = DateTime.UtcNow;
            job.MarkFailed(UserSafeError, 0, failedAtUtc);
            await FailPersonalNoteAsync(job, UserSafeError, failedAtUtc, ct);
            await unitOfWork.CommitAsync(ct);
            return ToResult(job);
        }

        var isPersonal = string.Equals(job.Kind, GenerationKind.Personal, StringComparison.OrdinalIgnoreCase);
        var attempts = 0;

        try
        {
            // Personal jobs load the tracked note first so the student's
            // requested focus can be carried into the generation context;
            // routing below reuses this same tracked instance. Shared jobs
            // pass a null focus.
            StudentStudyNote? personalNote = null;
            string? focusText = null;
            if (isPersonal && job.StudentStudyNoteId is int studentStudyNoteIdForFocus)
            {
                personalNote = await studentStudyNoteRepository.GetTrackedByIdAsync(studentStudyNoteIdForFocus, ct);
                focusText = personalNote?.RequestFocus;
            }

            var ctx = await studyNoteRepository.BuildGenerationContextAsync(
                job.TopicId,
                isPersonal ? job.RequestedByUserId : null,
                options.SampleQuestionCount,
                focusText,
                ct);

            if (ctx is null)
            {
                var failedAtUtc = DateTime.UtcNow;
                job.MarkFailed("Topic not found.", attempts, failedAtUtc);
                await FailPersonalNoteAsync(job, "Topic not found.", failedAtUtc, ct);
                await unitOfWork.CommitAsync(ct);
                return ToResult(job);
            }

            var threshold = isPersonal ? options.PersonalDeliveryThreshold : options.PassThreshold;

            GeneratedStudyNote? draft = null;
            StudyNoteGrade? grade = null;
            IReadOnlyList<VideoCandidate> videos = [];
            IReadOnlyList<string>? criticisms = null;
            string? searchedQuery = null;

            for (var attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                attempts = attempt;

                draft = await studyNoteAiService.GenerateAsync(ctx, criticisms, ct);
                ValidateDraftLengths(draft);

                // Search only on the first attempt; reuse for the revision unless the
                // revised draft asks for a different search.
                if (attempt == 1 || !string.Equals(draft.VideoSearchQuery, searchedQuery, StringComparison.Ordinal))
                {
                    videos = await SearchVideosAsync(draft.VideoSearchQuery, ct);
                    searchedQuery = draft.VideoSearchQuery;
                }

                grade = await studyNoteAiService.GradeAsync(ctx, draft, videos, ct);

                if (grade.Score >= threshold)
                    break;

                if (attempt == 1)
                    criticisms = grade.Criticisms;
            }

            var finalDraft = draft!;
            var finalGrade = grade!;

            var rankedVideos = videos
                .Select(video => new
                {
                    Video = video,
                    Relevance = finalGrade.VideoRelevanceByUrl.TryGetValue(video.Url, out var relevance) ? relevance : 0
                })
                .OrderByDescending(entry => entry.Relevance)
                .ToList();

            var videoUrl = rankedVideos.FirstOrDefault(entry => entry.Relevance >= MinPrimaryVideoRelevance)?.Video.Url;
            var suggestedVideosJson = rankedVideos.Count == 0
                ? null
                : JsonSerializer.Serialize(
                    rankedVideos.Take(3).Select(entry => new
                    {
                        entry.Video.Title,
                        entry.Video.Url,
                        entry.Video.Channel,
                        RelevanceScore = entry.Relevance
                    }),
                    SuggestedVideosJsonOptions);
            var breakdownJson = SerializeBreakdownJson(finalGrade);
            var nowUtc = DateTime.UtcNow;
            var supersededByManualEdit = false;

            if (isPersonal)
            {
                if (personalNote is null)
                    throw new InvalidOperationException("The personal study note linked to this generation job was not found.");

                if (finalGrade.Score >= options.PersonalDeliveryThreshold)
                {
                    personalNote.Complete(
                        finalDraft.Title,
                        finalDraft.Content,
                        finalDraft.KeyConcepts,
                        finalDraft.KeyFormulas,
                        finalDraft.WorkedExample,
                        videoUrl,
                        suggestedVideosJson,
                        finalDraft.VideoSearchQuery,
                        finalGrade.Score,
                        breakdownJson,
                        finalDraft.PromptVersion,
                        options.GeneratorModel,
                        options.VerifierModel,
                        nowUtc);
                }
                else
                {
                    personalNote.Fail(
                        $"This explanation didn't pass our quality check (score {finalGrade.Score}/100). Please try again later.",
                        nowUtc);
                }
            }
            else
            {
                var status = finalGrade.Score >= options.PassThreshold
                    ? StudyNoteStatus.Published
                    : finalGrade.Score >= options.BorderlineThreshold
                        ? StudyNoteStatus.NeedsReview
                        : StudyNoteStatus.Draft;

                var note = await studyNoteRepository.GetTrackedByTopicIdAsync(job.TopicId, ct);

                // I-4: a manual edit saved after this job was queued wins over the
                // graded draft — applying it would silently overwrite (and possibly
                // unpublish) the manual note. The job still completes with its
                // score/attempts and carries the superseded explanation.
                supersededByManualEdit = note is not null && note.UpdatedAt > job.EnqueuedAtUtc;

                if (!supersededByManualEdit)
                {
                    if (note is null)
                    {
                        note = new StudyNote(
                            job.TopicId,
                            finalDraft.Title,
                            finalDraft.Content,
                            finalDraft.KeyConcepts,
                            finalDraft.KeyFormulas,
                            finalDraft.WorkedExample,
                            videoUrl);
                        await studyNoteRepository.AddAsync(note, ct);
                    }

                    note.ApplyAiDraft(
                        new SharedNoteDraft(
                            finalDraft.Title,
                            finalDraft.Content,
                            finalDraft.KeyConcepts,
                            finalDraft.KeyFormulas,
                            finalDraft.WorkedExample,
                            videoUrl),
                        status,
                        finalGrade.Score,
                        breakdownJson,
                        finalDraft.PromptVersion,
                        options.GeneratorModel,
                        options.VerifierModel,
                        finalDraft.VideoSearchQuery,
                        suggestedVideosJson,
                        nowUtc);
                }
            }

            job.MarkCompleted(finalGrade.Score, attempts, nowUtc,
                supersededByManualEdit ? SupersededByManualEditError : null);
            await unitOfWork.CommitAsync(ct);
            return ToResult(job);
        }
        catch (Exception ex) when (IsHandledPipelineFailure(ex, ct))
        {
            logger.LogError(ex,
                "Study-note generation job {JobId} ({Kind}, topic {TopicId}) failed; persisting user-safe error only.",
                job.Id, job.Kind, job.TopicId);
            var failedAtUtc = DateTime.UtcNow;
            job.MarkFailed(UserSafeError, attempts, failedAtUtc);
            await FailPersonalNoteAsync(job, UserSafeError, failedAtUtc, ct);
            await unitOfWork.CommitAsync(ct);
            return ToResult(job);
        }
    }

    /// <summary>
    /// YouTube search is best-effort and gated: only when the feature is enabled and
    /// today's generation-job count is below the daily search cap; any provider
    /// failure falls back to no videos (the stored search query is the fallback).
    /// </summary>
    private async Task<IReadOnlyList<VideoCandidate>> SearchVideosAsync(string query, CancellationToken ct)
    {
        if (!options.Enabled)
            return [];

        var todayUtc = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
        var createdToday = await generationJobRepository.CountCreatedSinceAsync(todayUtc, ct);
        if (createdToday >= options.MaxYouTubeSearchesPerDay)
            return [];

        try
        {
            return await youtubeSearchService.SearchAsync(query, ct) ?? [];
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "YouTube video search failed; continuing without videos (search query fallback only).");
            return [];
        }
    }

    /// <summary>
    /// Provider/processing failures the pipeline fails in-handler (job + linked
    /// personal note, attempts stamped, sanitized message): invalid provider
    /// output, HTTP failures, non-caller timeouts/cancellation (an HttpClient
    /// timeout surfaces as <see cref="TimeoutException"/> or a
    /// <see cref="TaskCanceledException"/> that is not the caller's token), and
    /// EF update failures at commit. Caller cancellation is excluded so a host
    /// shutdown still propagates to the worker. The Application layer must not
    /// reference EF Core, so <c>DbUpdateException</c> is matched by full type
    /// name; the Infrastructure worker remains the backstop if the in-handler
    /// commit also fails.
    /// </summary>
    private static bool IsHandledPipelineFailure(Exception ex, CancellationToken ct) =>
        ex is InvalidOperationException or HttpRequestException or TimeoutException
        || (ex is OperationCanceledException && !ct.IsCancellationRequested)
        || ex.GetType().FullName == "Microsoft.EntityFrameworkCore.DbUpdateException";

    private async Task FailPersonalNoteAsync(StudyNoteGenerationJob job, string error, DateTime failedAtUtc, CancellationToken ct)
    {
        if (job.StudentStudyNoteId is not int studentStudyNoteId)
            return;

        var personalNote = await studentStudyNoteRepository.GetTrackedByIdAsync(studentStudyNoteId, ct);
        personalNote?.Fail(error, failedAtUtc);
    }

    private static void ValidateDraftLengths(GeneratedStudyNote draft)
    {
        if (string.IsNullOrWhiteSpace(draft.Title))
            throw new InvalidOperationException("Generated study note is missing a title.");
        if (string.IsNullOrWhiteSpace(draft.Content))
            throw new InvalidOperationException("Generated study note is missing content.");

        ValidateLength("title", draft.Title, MaxTitleLength);
        ValidateLength("content", draft.Content, MaxContentLength);
        ValidateLength("keyConcepts", draft.KeyConcepts, MaxKeyConceptsLength);
        ValidateLength("keyFormulas", draft.KeyFormulas, MaxKeyFormulasLength);
        ValidateLength("workedExample", draft.WorkedExample, MaxWorkedExampleLength);
    }

    private static void ValidateLength(string fieldName, string? value, int maxLength)
    {
        if (value is not null && value.Length > maxLength)
            throw new InvalidOperationException($"Generated {fieldName} exceeds the {maxLength}-character limit.");
    }

    /// <summary>
    /// Persisted breakdown shape: <c>{"scores":{...},"criticisms":[...]}</c> using the
    /// FINAL grade's criticisms (the ones that produced the persisted draft's routing
    /// decision), not an earlier attempt's. If the serialized form would exceed the
    /// 2000-character column, criticisms are dropped from the end (scores are kept)
    /// until it fits, so the stored value is always valid JSON within the limit.
    /// </summary>
    private static string SerializeBreakdownJson(StudyNoteGrade grade)
    {
        var criticisms = grade.Criticisms is null ? new List<string>() : grade.Criticisms.ToList();
        var scores = grade.Breakdown is null
            ? new Dictionary<string, int>()
            : new Dictionary<string, int>(grade.Breakdown);
        var json = JsonSerializer.Serialize(new { scores, criticisms });
        while (json.Length > MaxBreakdownJsonLength && criticisms.Count > 0)
        {
            criticisms.RemoveAt(criticisms.Count - 1);
            json = JsonSerializer.Serialize(new { scores, criticisms });
        }

        // M-3 backstop: scores alone must fit the column. The Gemini parse seam
        // caps/clamps verifier output, but if a pathological breakdown still
        // overflows, drop score entries from the end until it fits (an empty
        // scores object always fits).
        while (json.Length > MaxBreakdownJsonLength && scores.Count > 0)
        {
            scores.Remove(scores.Keys.Last());
            json = JsonSerializer.Serialize(new { scores, criticisms });
        }

        return json;
    }

    private static ProcessStudyNoteGenerationResult ToResult(StudyNoteGenerationJob job) =>
        new(job.Id, job.Status, job.FinalScore, job.AttemptCount);
}
