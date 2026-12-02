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
    [ProducesResponseType(typeof(StartAttemptResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Start([FromBody] StartAttemptRequest request, CancellationToken ct)
    {
        var response = await _sender.Send(
            new StartAttemptCommand(
                CurrentUserId,
                request.SubjectId,
                request.TopicId,
                request.TimeLimitMinutes,
                request.QuestionCount,
                request.AttemptAll,
                request.IncludePreviouslyAttempted),
            ct);

        return CreatedAtAction(nameof(Get), new { attemptId = response.AttemptId }, response);
    }

    [HttpPost("{attemptId:int}/submit")]
    [ProducesResponseType(typeof(SubmitAttemptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit(
        [FromRoute] int attemptId,
        [FromBody] List<SubmitAnswer>? answers,
        CancellationToken ct) =>
        Ok(await _sender.Send(new SubmitAttemptAnswersCommand(
            CurrentUserId,
            attemptId,
            (answers ?? []).Select(a => new SubmitAnswerDto(
                a.QuestionId,
                a.SelectedOptionId,
                Math.Max(0, a.TimeTakenSeconds))).ToList()), ct));

    [HttpGet("{attemptId:int}")]
    [ProducesResponseType(typeof(AttemptDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get([FromRoute] int attemptId, CancellationToken ct)
    {
        var attempt = await _sender.Send(new GetAttemptDetailQuery(CurrentUserId, attemptId), ct);
        if (attempt is null)
        {
            return Problem(
                title: "Not found",
                detail: $"Attempt with ID {attemptId} was not found.",
                statusCode: StatusCodes.Status404NotFound,
                type: "https://jamquest.app/problems/not-found");
        }

        return Ok(attempt);
    }

    [HttpGet("{attemptId:int}/questions")]
    [ProducesResponseType(typeof(PagedResult<QuestionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetQuestions(
        [FromRoute] int attemptId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var result = await _sender.Send(new GetAttemptQuestionsQuery(CurrentUserId, attemptId, page, pageSize), ct);
        return Ok(result);
    }

    [HttpPost("smart-retake")]
    [ProducesResponseType(typeof(SmartRetakeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SmartRetake(
        [FromBody] CreateSmartRetakeRequest request,
        CancellationToken ct)
    {
        var response = await _sender.Send(new CreateSmartRetakeCommand(
            CurrentUserId,
            request.SourceAttemptId,
            request.SubjectId,
            request.TopicId,
            request.QuestionCount,
            request.TimeLimitMinutes), ct);

        return CreatedAtAction(nameof(Get), new { attemptId = response.AttemptId }, response);
    }

    [HttpPost("{attemptId:int}/answers/{questionId:int}/error-tag")]
    [ProducesResponseType(typeof(AnswerErrorTagDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TagError(
        [FromRoute] int attemptId,
        [FromRoute] int questionId,
        [FromBody] TagAnswerErrorRequest request,
        CancellationToken ct) =>
        Ok(await _sender.Send(
            new TagAnswerErrorCommand(CurrentUserId, attemptId, questionId, request.Category),
            ct));

    [HttpGet("history")]
    [ProducesResponseType(typeof(PagedResult<AttemptHistoryItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> History(
        [FromQuery] int? subjectId,
        [FromQuery] int? topicId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetAttemptHistoryQuery(CurrentUserId, subjectId, topicId, page, pageSize), ct));

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(DashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Dashboard(
        [FromQuery] int? subjectId,
        [FromQuery] int? topicId,
        CancellationToken ct) =>
        Ok(await _sender.Send(new GetDashboardQuery(CurrentUserId, subjectId, topicId), ct));
}
