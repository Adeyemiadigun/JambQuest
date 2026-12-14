using JamQuest.Application.DTOs;
using JamQuest.Application.Features.StudyNotes.Commands;
using JamQuest.Application.Features.StudyNotes.Queries;
using JamQuest.Application.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/study-notes")]
[Authorize]
public class StudyNotesController : JamQuestControllerBase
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
            return StudyNoteNotFound(topicId);
        }

        return Ok(note);
    }

    [HttpPost("topic/{topicId:int}/request-personal")]
    [ProducesResponseType(typeof(StudentStudyNoteDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RequestPersonal(
        [FromRoute] int topicId,
        [FromBody] RequestPersonalStudyNoteRequest? request,
        CancellationToken ct) =>
        Accepted(await _sender.Send(new RequestPersonalStudyNoteCommand(CurrentUserId, topicId, request?.FocusText), ct));

    [HttpGet("mine")]
    [ProducesResponseType(typeof(PagedResult<StudentStudyNoteDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetMyStudyNotesQuery(CurrentUserId, page, pageSize), ct));

    [HttpGet("mine/{noteId:int}")]
    [ProducesResponseType(typeof(StudentStudyNoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMineById([FromRoute] int noteId, CancellationToken ct)
    {
        var note = await _sender.Send(new GetMyStudyNoteQuery(CurrentUserId, noteId), ct);
        if (note is null)
        {
            return PersonalStudyNoteNotFound(noteId);
        }

        return Ok(note);
    }

    [HttpPost("topic/{topicId:int}/save")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Save([FromRoute] int topicId, CancellationToken ct)
    {
        await _sender.Send(new SaveStudyNoteCommand(CurrentUserId, topicId, Saved: true), ct);
        return NoContent();
    }

    [HttpDelete("topic/{topicId:int}/save")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Unsave([FromRoute] int topicId, CancellationToken ct)
    {
        await _sender.Send(new SaveStudyNoteCommand(CurrentUserId, topicId, Saved: false), ct);
        return NoContent();
    }

    [HttpGet("library")]
    [ProducesResponseType(typeof(IReadOnlyList<RevisionLibraryItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLibrary(CancellationToken ct) =>
        Ok(await _sender.Send(new GetStudyNoteLibraryQuery(CurrentUserId), ct));

    [HttpPost("topic/{topicId:int}/generate")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(typeof(StudyNoteGenerationJobStatus), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Generate([FromRoute] int topicId, CancellationToken ct)
    {
        var job = await _sender.Send(new GenerateStudyNoteCommand(topicId, CurrentUserId), ct);
        return Accepted(job);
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

    [HttpGet("admin/topic/{topicId:int}")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(typeof(StudyNoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAdmin([FromRoute] int topicId, CancellationToken ct)
    {
        var note = await _sender.Send(new GetAdminStudyNoteQuery(topicId), ct);
        if (note is null)
        {
            return StudyNoteNotFound(topicId);
        }

        return Ok(note);
    }

    [HttpGet("admin/review")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(typeof(PagedResult<StudyNoteReviewItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReviewQueue(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetStudyNoteReviewQueueQuery(page, pageSize), ct));

    [HttpGet("admin/jobs")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(typeof(PagedResult<StudyNoteJobDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetJobs(
        [FromQuery] int? topicId = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetStudyNoteJobsQuery(topicId, status, page, pageSize), ct));

    [HttpPost("admin/topic/{topicId:int}/review")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Review(
        [FromRoute] int topicId,
        [FromBody] ReviewStudyNoteRequest request,
        CancellationToken ct)
    {
        await _sender.Send(new ReviewStudyNoteCommand(topicId, request.Action), ct);
        return NoContent();
    }

    private IActionResult PersonalStudyNoteNotFound(int noteId) =>
        Problem(
            title: "Not found",
            detail: $"Personal study note {noteId} was not found.",
            statusCode: StatusCodes.Status404NotFound,
            type: "https://jamquest.app/problems/not-found");

    private IActionResult StudyNoteNotFound(int topicId) =>
        Problem(
            title: "Not found",
            detail: $"Study note for topic {topicId} was not found.",
            statusCode: StatusCodes.Status404NotFound,
            type: "https://jamquest.app/problems/not-found");
}
