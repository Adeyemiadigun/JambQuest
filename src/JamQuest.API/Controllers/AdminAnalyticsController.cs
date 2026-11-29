using JamQuest.Application.Features.Analytics.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/admin/analytics")]
[Authorize(Policy = "Admin")]
[EnableRateLimiting("admin-compute")]
public class AdminAnalyticsController : ControllerBase
{
    private readonly ISender _sender;

    public AdminAnalyticsController(ISender sender) => _sender = sender;

    [HttpPost("compute-trends/{subjectId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ComputeTrends([FromRoute] int subjectId, CancellationToken ct) =>
        Ok(new { Computed = await _sender.Send(new ComputeTopicTrendsCommand(subjectId), ct) });

    [HttpPost("compute-question-models/{subjectId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ComputeQuestionModels(
        [FromRoute] int subjectId,
        [FromQuery] double similarityThreshold = 0.82,
        CancellationToken ct = default) =>
        Ok(new { Computed = await _sender.Send(new ComputeQuestionModelsCommand(subjectId, similarityThreshold), ct) });
}
