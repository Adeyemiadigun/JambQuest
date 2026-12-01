using JamQuest.Application.Features.Analytics.Commands;
using JamQuest.Application.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/admin/analytics")]
[Authorize(Policy = "Admin")]
[EnableRateLimiting("admin-compute")]
public class AdminAnalyticsController(ISender sender, IQuestionModelJobQueue jobQueue) : ControllerBase
{
    [HttpPost("compute-trends/{subjectId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ComputeTrends([FromRoute] int subjectId, CancellationToken ct) =>
        Ok(new { Computed = await sender.Send(new ComputeTopicTrendsCommand(subjectId), ct) });

    [HttpPost("compute-question-models/{subjectId:int}")]
    [ProducesResponseType(typeof(QuestionModelJobStatus), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public IActionResult ComputeQuestionModels(
        [FromRoute] int subjectId,
        [FromQuery] double similarityThreshold = 0.82)
    {
        if (subjectId <= 0)
        {
            return Problem(
                title: "Invalid subject",
                detail: "Valid subject is required.",
                statusCode: StatusCodes.Status400BadRequest,
                type: "https://jamquest.app/problems/validation-error");
        }

        if (similarityThreshold <= 0 || similarityThreshold > 1)
        {
            return Problem(
                title: "Invalid threshold",
                detail: "Similarity threshold must be between 0 (exclusive) and 1 (inclusive).",
                statusCode: StatusCodes.Status400BadRequest,
                type: "https://jamquest.app/problems/validation-error");
        }

        var job = jobQueue.Enqueue(subjectId, similarityThreshold);
        return AcceptedAtAction(nameof(GetJobStatus), new { jobId = job.JobId }, job);
    }

    [HttpGet("jobs/{jobId:guid}")]
    [ProducesResponseType(typeof(QuestionModelJobStatus), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public IActionResult GetJobStatus([FromRoute] Guid jobId)
    {
        var job = jobQueue.GetStatus(jobId);
        if (job is null)
        {
            return Problem(
                title: "Not found",
                detail: $"Job {jobId} was not found.",
                statusCode: StatusCodes.Status404NotFound,
                type: "https://jamquest.app/problems/not-found");
        }

        return Ok(job);
    }
}
