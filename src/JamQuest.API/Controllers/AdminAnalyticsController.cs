using JamQuest.Application.Features.Analytics.Commands;
using JamQuest.Application.Features.Analytics.Queries;
using JamQuest.Application.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/admin/analytics")]
[Authorize(Policy = "Admin")]
public class AdminAnalyticsController(ISender sender) : ControllerBase
{
    [HttpPost("compute-trends/{subjectId:int}")]
    [EnableRateLimiting("admin-compute")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ComputeTrends([FromRoute] int subjectId, CancellationToken ct) =>
        Ok(new { Computed = await sender.Send(new ComputeTopicTrendsCommand(subjectId), ct) });

    [HttpPost("compute-question-models/{subjectId:int}")]
    [EnableRateLimiting("admin-compute")]
    [ProducesResponseType(typeof(QuestionModelJobStatus), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ComputeQuestionModels(
        [FromRoute] int subjectId,
        [FromQuery] double similarityThreshold = 0.82,
        CancellationToken ct = default)
    {
        var job = await sender.Send(new EnqueueQuestionModelJobCommand(subjectId, similarityThreshold), ct);
        return AcceptedAtAction(nameof(GetJobStatus), new { jobId = job.JobId }, job);
    }

    [HttpGet("jobs/{jobId:guid}")]
    [ProducesResponseType(typeof(QuestionModelJobStatus), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetJobStatus([FromRoute] Guid jobId, CancellationToken ct)
    {
        var job = await sender.Send(new GetQuestionModelJobStatusQuery(jobId), ct);
        return Ok(job);
    }
}
