using JamQuest.Application.DTOs;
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
    [ProducesResponseType(typeof(PagedResult<QuestionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetForSubtopic(
        [FromRoute] int subtopicId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetQuestionsForSubtopicQuery(subtopicId, page, pageSize), ct));
}
