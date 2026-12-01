using JamQuest.Application.DTOs;
using JamQuest.Application.Features.StudyNotes.Commands;
using JamQuest.Application.Features.StudyNotes.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/study-notes")]
[Authorize]
public class StudyNotesController : ControllerBase
{
    private readonly ISender _sender;

    public StudyNotesController(ISender sender) => _sender = sender;

    [HttpGet("topic/{topicId:int}")]
    [ProducesResponseType(typeof(StudyNoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get([FromRoute] int topicId, CancellationToken ct)
    {
        var note = await _sender.Send(new GetStudyNoteQuery(topicId), ct);
        if (note is null)
        {
            return Problem(
                title: "Not found",
                detail: $"Study note for topic {topicId} was not found.",
                statusCode: StatusCodes.Status404NotFound,
                type: "https://jamquest.app/problems/not-found");
        }

        return Ok(note);
    }

    [HttpPut("topic/{topicId:int}")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(typeof(StudyNoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upsert(
        [FromRoute] int topicId,
        [FromBody] UpsertStudyNoteRequest request,
        CancellationToken ct) =>
        Ok(await _sender.Send(new UpsertStudyNoteCommand(
            topicId,
            request.Title,
            request.Content,
            request.KeyConcepts,
            request.KeyFormulas,
            request.WorkedExample,
            request.VideoUrl), ct));
}
