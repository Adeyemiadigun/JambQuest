using JamQuest.Application.Features.Analytics.Commands;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Exceptions;
using JamQuest.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JamQuest.Infrastructure.Services;

public sealed class QuestionModelJobQueue(IServiceScopeFactory scopeFactory) : IQuestionModelJobQueue
{
    private const int MaxPendingJobs = 64;
    private readonly SemaphoreSlim _signal = new(0, int.MaxValue);

    internal Task WaitForSignalAsync(TimeSpan timeout, CancellationToken ct) =>
        _signal.WaitAsync(timeout, ct);

    public async Task<QuestionModelJobStatus> EnqueueAsync(
        int subjectId,
        double similarityThreshold,
        CancellationToken ct = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var pendingCount = await db.QuestionModelJobs
            .CountAsync(j => j.Status == "queued" || j.Status == "running", ct);
        if (pendingCount >= MaxPendingJobs)
        {
            throw new BusinessRuleViolationException(
                "JobQueueFull",
                "Question model job queue is currently full. Please retry later.");
        }

        var job = new QuestionModelJob(subjectId, similarityThreshold, DateTime.UtcNow);
        await db.QuestionModelJobs.AddAsync(job, ct);
        await db.SaveChangesAsync(ct);

        _signal.Release();
        return ToStatus(job);
    }

    public async Task<QuestionModelJobStatus?> GetStatusAsync(Guid jobId, CancellationToken ct = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var job = await db.QuestionModelJobs
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == jobId, ct);

        return job is null ? null : ToStatus(job);
    }

    internal static QuestionModelJobStatus ToStatus(QuestionModelJob job) =>
        new(
            JobId: job.Id,
            SubjectId: job.SubjectId,
            SimilarityThreshold: job.SimilarityThreshold,
            Status: job.Status,
            ComputedModels: job.ComputedModels,
            Error: job.Error,
            EnqueuedAtUtc: job.EnqueuedAtUtc,
            StartedAtUtc: job.StartedAtUtc,
            CompletedAtUtc: job.CompletedAtUtc);
}

public sealed class QuestionModelJobWorker(
    QuestionModelJobQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<QuestionModelJobWorker> logger) : BackgroundService
{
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
                    logger.LogWarning(ex, "Failed to sweep stale running QuestionModelJobs.");
                }

                nextStaleSweepUtc = DateTime.UtcNow.Add(StaleSweepInterval);
            }

            QuestionModelJobStatus? claimedJob = null;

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
                logger.LogWarning(ex, "Failed to poll QuestionModelJobs table; retrying after interval.");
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

    private async Task<QuestionModelJobStatus?> ClaimNextQueuedJobAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var job = await db.QuestionModelJobs
                .FromSqlRaw(
                    """
                    SELECT * FROM "QuestionModelJobs"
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

            job.MarkRunning(DateTime.UtcNow);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return QuestionModelJobQueue.ToStatus(job);
        });
    }

    private async Task ProcessClaimedJobAsync(QuestionModelJobStatus job, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var computed = await sender.Send(
                new ComputeQuestionModelsCommand(job.SubjectId, job.SimilarityThreshold),
                stoppingToken);

            await UpdateJobAsync(job.JobId, entity => entity.MarkCompleted(computed, DateTime.UtcNow), CancellationToken.None);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            await UpdateJobAsync(job.JobId, entity => entity.MarkCancelled("Host shutting down.", DateTime.UtcNow), CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Question model compute job {JobId} for SubjectId {SubjectId} failed.", job.JobId, job.SubjectId);
            await UpdateJobAsync(job.JobId, entity => entity.MarkFailed(ex.Message, DateTime.UtcNow), CancellationToken.None);
        }
    }

    private async Task UpdateJobAsync(Guid jobId, Action<QuestionModelJob> mutate, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entity = await db.QuestionModelJobs.FirstOrDefaultAsync(j => j.Id == jobId, ct);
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
        var staleJobs = await db.QuestionModelJobs
            .Where(j => j.Status == "running" && j.StartedAtUtc != null && j.StartedAtUtc < cutoff)
            .ToListAsync(ct);

        if (staleJobs.Count == 0)
            return 0;

        foreach (var staleJob in staleJobs)
            staleJob.MarkFailed("Job timed out or worker terminated unexpectedly.", now);

        await db.SaveChangesAsync(ct);
        logger.LogWarning("Recovered {StaleJobCount} stale running QuestionModelJob(s).", staleJobs.Count);
        return staleJobs.Count;
    }
}
