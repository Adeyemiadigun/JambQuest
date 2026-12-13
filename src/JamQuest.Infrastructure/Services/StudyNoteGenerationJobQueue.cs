using JamQuest.Application.Features.StudyNotes.Commands;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JamQuest.Infrastructure.Services;

public sealed class StudyNoteGenerationJobQueue(IServiceScopeFactory scopeFactory) : IStudyNoteGenerationJobQueue
{
    private readonly SemaphoreSlim _signal = new(0, int.MaxValue);

    // Serializes the active-job check + insert below so two concurrent
    // in-process EnqueueAsync calls cannot both pass the dedupe check.
    private readonly SemaphoreSlim _enqueueGate = new(1, 1);

    internal Task WaitForSignalAsync(TimeSpan timeout, CancellationToken ct) =>
        _signal.WaitAsync(timeout, ct);

    public async Task<StudyNoteGenerationJobStatus> EnqueueAsync(
        string kind,
        int topicId,
        int requestedByUserId,
        int? studentStudyNoteId,
        CancellationToken ct = default)
    {
        var normalizedKind = GenerationKind.Normalize(kind);

        await _enqueueGate.WaitAsync(ct);
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Dedupe (spec section 5.3): at most one queued/running shared job per topic
            // and one per student+topic for personal jobs. The EF query is only a
            // prefilter for candidate rows; FindActiveJob applies the full rule.
            var candidates = await db.StudyNoteGenerationJobs
                .AsNoTracking()
                .Where(j => j.Kind == normalizedKind
                    && j.TopicId == topicId
                    && (j.Status == StudyNoteJobStatus.Queued || j.Status == StudyNoteJobStatus.Running))
                .OrderBy(j => j.EnqueuedAtUtc)
                .ToListAsync(ct);

            var active = FindActiveJob(candidates, normalizedKind, topicId, requestedByUserId);
            if (active is not null)
                return ToStatus(active);

            var job = new StudyNoteGenerationJob(normalizedKind, topicId, requestedByUserId, studentStudyNoteId, DateTime.UtcNow);
            await db.StudyNoteGenerationJobs.AddAsync(job, ct);
            await db.SaveChangesAsync(ct);

            _signal.Release();
            return ToStatus(job);
        }
        finally
        {
            _enqueueGate.Release();
        }
    }

    public async Task<StudyNoteGenerationJobStatus?> GetStatusAsync(Guid jobId, CancellationToken ct = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var job = await db.StudyNoteGenerationJobs
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == jobId, ct);

        return job is null ? null : ToStatus(job);
    }

    /// <summary>
    /// The active (queued/running) job for a kind/topic, honouring the
    /// per-student rule for personal jobs, earliest enqueued first. Extracted
    /// as a pure seam so dedupe behaviour is unit-testable without a database.
    /// </summary>
    internal static StudyNoteGenerationJob? FindActiveJob(
        IEnumerable<StudyNoteGenerationJob> jobs,
        string normalizedKind,
        int topicId,
        int requestedByUserId)
    {
        var isPersonal = string.Equals(normalizedKind, GenerationKind.Personal, StringComparison.OrdinalIgnoreCase);

        return jobs
            .Where(j => string.Equals(j.Kind, normalizedKind, StringComparison.OrdinalIgnoreCase)
                && j.TopicId == topicId
                && (j.Status == StudyNoteJobStatus.Queued || j.Status == StudyNoteJobStatus.Running)
                && (!isPersonal || j.RequestedByUserId == requestedByUserId))
            .OrderBy(j => j.EnqueuedAtUtc)
            .ThenBy(j => j.Id)
            .FirstOrDefault();
    }

    internal static StudyNoteGenerationJobStatus ToStatus(StudyNoteGenerationJob job) =>
        new(
            JobId: job.Id,
            Kind: job.Kind,
            TopicId: job.TopicId,
            StudentStudyNoteId: job.StudentStudyNoteId,
            RequestedByUserId: job.RequestedByUserId,
            Status: job.Status,
            AttemptCount: job.AttemptCount,
            FinalScore: job.FinalScore,
            Error: job.Error,
            EnqueuedAtUtc: job.EnqueuedAtUtc,
            StartedAtUtc: job.StartedAtUtc,
            CompletedAtUtc: job.CompletedAtUtc);
}

public sealed class StudyNoteGenerationJobWorker(
    StudyNoteGenerationJobQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<StudyNoteGenerationJobWorker> logger) : BackgroundService
{
    // Provider/unhandled exceptions can embed raw response bodies; only this
    // generic text is ever persisted to the job. Full detail goes to the log.
    private const string UserSafeError = "AI generation failed. Please try again later.";

    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan StaleJobTimeout = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan StaleSweepInterval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var nextStaleSweepUtc = DateTime.MinValue;

        while (!stoppingToken.IsCancellationRequested)
        {
            if (DateTime.UtcNow >= nextStaleSweepUtc)
            {
                try
                {
                    await RecoverStaleRunningJobsAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to sweep stale running StudyNoteGenerationJobs.");
                }

                nextStaleSweepUtc = DateTime.UtcNow.Add(StaleSweepInterval);
            }

            StudyNoteGenerationJobStatus? claimedJob = null;

            try
            {
                claimedJob = await ClaimNextQueuedJobAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to poll StudyNoteGenerationJobs table; retrying after interval.");
            }

            if (claimedJob is null)
            {
                try
                {
                    await queue.WaitForSignalAsync(PollInterval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }

                continue;
            }

            await ProcessClaimedJobAsync(claimedJob, stoppingToken);
        }
    }

    private async Task<StudyNoteGenerationJobStatus?> ClaimNextQueuedJobAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var job = await db.StudyNoteGenerationJobs
                .FromSqlRaw(
                    """
                    SELECT * FROM "StudyNoteGenerationJobs"
                    WHERE "Status" = 'queued'
                    ORDER BY "EnqueuedAtUtc" ASC
                    FOR UPDATE SKIP LOCKED
                    LIMIT 1
                    """)
                .FirstOrDefaultAsync(ct);

            if (job is null)
            {
                await tx.RollbackAsync(ct);
                return null;
            }

            // Deliberately NOT marked running here (unlike QuestionModelJobWorker):
            // the pipeline handler owns the queued -> running transition and
            // no-ops any job that is not queued, so pre-marking here would make
            // every job a no-op. The worker runs sequentially in a single
            // instance (spec section 6) and the row lock above stops a concurrent poll
            // from claiming the same row inside this transaction; the handler
            // commits the running transition immediately after.
            await tx.CommitAsync(ct);

            return StudyNoteGenerationJobQueue.ToStatus(job);
        });
    }

    private async Task ProcessClaimedJobAsync(StudyNoteGenerationJobStatus job, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            // The handler owns completed/failed routing for handled provider
            // errors and persists only the sanitized message; on success the
            // worker marks nothing further.
            await sender.Send(new ProcessStudyNoteGenerationJobCommand(job.JobId), stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            await UpdateJobAsync(job.JobId, entity => entity.MarkCancelled("Host shutting down.", DateTime.UtcNow), CancellationToken.None);
        }
        catch (EntityNotFoundException ex)
        {
            // Job row vanished between claim and pipeline load: skip it without
            // retry and without trying to persist a failure onto a missing row.
            logger.LogWarning(ex, "Study-note generation job {JobId} for TopicId {TopicId} was not found; skipping.", job.JobId, job.TopicId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Study-note generation job {JobId} for TopicId {TopicId} failed.", job.JobId, job.TopicId);
            await UpdateJobAsync(job.JobId, entity => entity.MarkFailed(UserSafeError, entity.AttemptCount, DateTime.UtcNow), CancellationToken.None);
        }
    }

    private async Task UpdateJobAsync(Guid jobId, Action<StudyNoteGenerationJob> mutate, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entity = await db.StudyNoteGenerationJobs.FirstOrDefaultAsync(j => j.Id == jobId, ct);
        if (entity is null)
            return;

        mutate(entity);
        await db.SaveChangesAsync(ct);
    }

    internal async Task<int> RecoverStaleRunningJobsAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;
        var cutoff = now - StaleJobTimeout;
        var staleJobs = await db.StudyNoteGenerationJobs
            .Where(j => j.Status == StudyNoteJobStatus.Running && j.StartedAtUtc != null && j.StartedAtUtc < cutoff)
            .ToListAsync(ct);

        if (staleJobs.Count == 0)
            return 0;

        foreach (var staleJob in staleJobs)
            staleJob.MarkFailed("Job timed out or worker terminated unexpectedly.", staleJob.AttemptCount, now);

        await db.SaveChangesAsync(ct);
        logger.LogWarning("Recovered {StaleJobCount} stale running StudyNoteGenerationJob(s).", staleJobs.Count);
        return staleJobs.Count;
    }
}
