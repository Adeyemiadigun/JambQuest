using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Attempts.Commands;
using JamQuest.Application.Features.Attempts.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/attempts")]
[Authorize]
public class AttemptsController : JamQuestControllerBase
{
    private readonly ISender _sender;

    public AttemptsController(ISender sender) => _sender = sender;

    [HttpPost("start")]
    public async Task<IActionResult> Start([FromBody] StartAttemptRequest request, CancellationToken ct) =>
        Ok(await _sender.Send(new StartAttemptCommand(CurrentUserId, request.SubjectId, request.SubtopicId, request.TimeLimitMinutes), ct));

    [HttpPost("{attemptId:int}/submit")]
    public async Task<IActionResult> Submit(
        [FromRoute] int attemptId,
        [FromBody] List<SubmitAnswer> answers,
        CancellationToken ct) =>
        Ok(await _sender.Send(new SubmitAttemptAnswersCommand(
            CurrentUserId,
            attemptId,
            answers.Select(a => new SubmitAnswerDto(a.QuestionId, a.SelectedOptionId)).ToList()), ct));

    [HttpGet("{attemptId:int}")]
    public async Task<IActionResult> Get([FromRoute] int attemptId, CancellationToken ct)
    {
        var attempt = await _sender.Send(new GetAttemptDetailQuery(CurrentUserId, attemptId), ct);
        return attempt is null ? NotFound() : Ok(attempt);
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct) =>
        Ok(await _sender.Send(new GetDashboardQuery(CurrentUserId), ct));
}
