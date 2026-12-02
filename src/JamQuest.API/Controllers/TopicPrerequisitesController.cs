using JamQuest.Application.DTOs;
using JamQuest.Application.Features.TopicPrerequisites.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/topic-prerequisites")]
[Authorize]
public class TopicPrerequisitesController : JamQuestControllerBase
{
    private readonly ISender _sender;

    public TopicPrerequisitesController(ISender sender) => _sender = sender;

    [HttpGet("weak-foundations")]
    [ProducesResponseType(typeof(List<WeakFoundationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> WeakFoundations(CancellationToken ct) =>
        Ok(await _sender.Send(new GetWeakFoundationsQuery(CurrentUserId), ct));

    [HttpGet("{topicId:int}")]
    [ProducesResponseType(typeof(List<TopicPrerequisiteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get([FromRoute] int topicId, CancellationToken ct) =>
        Ok(await _sender.Send(new GetTopicPrerequisitesQuery(topicId), ct));
}
