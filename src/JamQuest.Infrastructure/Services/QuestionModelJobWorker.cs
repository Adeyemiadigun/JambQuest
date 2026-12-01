using System.Collections.Concurrent;
using System.Threading.Channels;
using JamQuest.Application.Features.Analytics.Commands;
using JamQuest.Application.Interfaces;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace JamQuest.Infrastructure.Services;

public sealed class QuestionModelJobQueue : IQuestionModelJobQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateBounded<Guid>(
        new BoundedChannelOptions(64) { FullMode = BoundedChannelFullMode.Wait });

    private readonly ConcurrentDictionary<Guid, QuestionModelJobStatus> _jobs = new();

    public ChannelReader<Guid> Reader => _channel.Reader;

    public QuestionModelJobStatus Enqueue(int subjectId, double similarityThreshold)
    {
        PruneOldCompletedJobs();

        var jobId = Guid.NewGuid();
        var status = new QuestionModelJobStatus(
            JobId: jobId,
            SubjectId: subjectId,
            SimilarityThreshold: similarityThreshold,
            Status: "queued",
            ComputedModels: null,
            Error: null,
            EnqueuedAtUtc: DateTime.UtcNow,
            StartedAtUtc: null,
            CompletedAtUtc: null);

        _jobs[jobId] = status;
        if (!_channel.Writer.TryWrite(jobId))
            throw new InvalidOperationException("Question model job queue is currently full. Please retry later.");

        return status;
    }

    public QuestionModelJobStatus? GetStatus(Guid jobId) =>
        _jobs.TryGetValue(jobId, out var status) ? status : null;

    internal void UpdateStatus(Guid jobId, Func<QuestionModelJobStatus, QuestionModelJobStatus> update)
    {
        if (_jobs.TryGetValue(jobId, out var current))
            _jobs[jobId] = update(current);
    }

    private void PruneOldCompletedJobs()
    {
        if (_jobs.Count < 100) return;

        var cutoff = DateTime.UtcNow.AddHours(-24);
        foreach (var pair in _jobs)
        {
            if (pair.Value.CompletedAtUtc is DateTime completed && completed < cutoff)
                _jobs.TryRemove(pair.Key, out _);
        }
    }
}

public sealed class QuestionModelJobWorker(
    QuestionModelJobQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<QuestionModelJobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var jobId in queue.Reader.ReadAllAsync(stoppingToken))
        {
            var job = queue.GetStatus(jobId);
            if (job is null) continue;

            queue.UpdateStatus(jobId, s => s with { Status = "running", StartedAtUtc = DateTime.UtcNow });

            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                var computed = await sender.Send(
                    new ComputeQuestionModelsCommand(job.SubjectId, job.SimilarityThreshold),
                    stoppingToken);

                queue.UpdateStatus(jobId, s => s with
                {
                    Status = "completed",
                    ComputedModels = computed,
                    CompletedAtUtc = DateTime.UtcNow
                });
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                queue.UpdateStatus(jobId, s => s with
                {
                    Status = "cancelled",
                    Error = "Host shutting down.",
                    CompletedAtUtc = DateTime.UtcNow
                });
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Question model compute job {JobId} for SubjectId {SubjectId} failed.", jobId, job.SubjectId);
                queue.UpdateStatus(jobId, s => s with
                {
                    Status = "failed",
                    Error = ex.Message,
                    CompletedAtUtc = DateTime.UtcNow
                });
            }
        }
    }
}
