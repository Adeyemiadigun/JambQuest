using JamQuest.Application.DTOs;
using JamQuest.Application.Features.TopicPrerequisites.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/admin/topic-prerequisites")]
[Authorize(Policy = "Admin")]
public class AdminTopicPrerequisitesController : ControllerBase
{
    private readonly ISender _sender;

    public AdminTopicPrerequisitesController(ISender sender) => _sender = sender;

    [HttpPost]
    [ProducesResponseType(typeof(TopicPrerequisiteDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateTopicPrerequisiteRequest request,
        CancellationToken ct)
    {
        var created = await _sender.Send(
            new CreateTopicPrerequisiteCommand(request.TopicId, request.PrerequisiteTopicId, request.Strength),
            ct);

        return Created($"/api/v1/admin/topic-prerequisites/{created.TopicId}/{created.PrerequisiteTopicId}", created);
    }

    [HttpDelete("{topicId:int}/{prerequisiteTopicId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        [FromRoute] int topicId,
        [FromRoute] int prerequisiteTopicId,
        CancellationToken ct)
    {
        await _sender.Send(new DeleteTopicPrerequisiteCommand(topicId, prerequisiteTopicId), ct);
        return NoContent();
    }
}
