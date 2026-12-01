using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Questions.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/questions")]
[Authorize]
public class QuestionsController : JamQuestControllerBase
{
    private readonly ISender _sender;

    public QuestionsController(ISender sender) => _sender = sender;

    [HttpGet("topic/{topicId:int}")]
    [ProducesResponseType(typeof(PagedResult<QuestionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetForTopic(
        [FromRoute] int topicId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetQuestionsForTopicQuery(topicId, page, pageSize), ct));

    [HttpGet("availability")]
    [ProducesResponseType(typeof(QuestionPoolAvailabilityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAvailability(
        [FromQuery] int subjectId,
        [FromQuery] int? topicId,
        CancellationToken ct) =>
        Ok(await _sender.Send(new GetQuestionPoolAvailabilityQuery(CurrentUserId, subjectId, topicId), ct));
}