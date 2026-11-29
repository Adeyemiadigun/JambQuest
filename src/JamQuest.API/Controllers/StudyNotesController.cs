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

    [HttpGet("subtopic/{subtopicId:int}")]
    public async Task<IActionResult> Get([FromRoute] int subtopicId, CancellationToken ct)
    {
        var note = await _sender.Send(new GetStudyNoteQuery(subtopicId), ct);
        return note is null ? NotFound() : Ok(note);
    }
}
