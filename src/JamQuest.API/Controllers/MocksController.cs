using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Mocks.Commands;
using JamQuest.Application.Features.Mocks.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/mocks")]
[Authorize]
public sealed class MocksController : JamQuestControllerBase
{
    private readonly ISender _sender;

    public MocksController(ISender sender) => _sender = sender;

    [HttpPost("start")]
    [ProducesResponseType(typeof(StartUtmeMockResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Start(
        [FromBody] StartUtmeMockRequest request,
        CancellationToken ct)
    {
        var response = await _sender.Send(new StartUtmeMockCommand(
            CurrentUserId,
            request.SubjectIds,
            request.TargetCutoff,
            request.TimeLimitMinutes,
            request.Seed), ct);

        return CreatedAtAction(nameof(Summary), new { attemptId = response.AttemptId }, response);
    }

    [HttpGet("{attemptId:int}/summary")]
    [ProducesResponseType(typeof(UtmeMockSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Summary(
        [FromRoute] int attemptId,
        CancellationToken ct)
    {
        var summary = await _sender.Send(new GetUtmeMockSummaryQuery(CurrentUserId, attemptId), ct);
        return Ok(summary);
    }

    [HttpGet("history")]
    [ProducesResponseType(typeof(PagedResult<UtmeMockSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> History(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _sender.Send(new GetUtmeMockHistoryQuery(CurrentUserId, page, pageSize), ct);
        return Ok(result);
    }
}
