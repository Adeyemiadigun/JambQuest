using JamQuest.Application.Features.Questions.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/questions")]
[Authorize]
public class QuestionsController : ControllerBase
{
    private readonly ISender _sender;

    public QuestionsController(ISender sender) => _sender = sender;

    [HttpGet("subtopic/{subtopicId:int}")]
    public async Task<IActionResult> GetForSubtopic([FromRoute] int subtopicId, CancellationToken ct) =>
        Ok(await _sender.Send(new GetQuestionsForSubtopicQuery(subtopicId), ct));
}
