using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Analytics.Queries;
using JamQuest.Application.Features.Attempts.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/analytics")]
[Authorize]
public class AnalyticsController : JamQuestControllerBase
{
    private readonly ISender _sender;

    public AnalyticsController(ISender sender) => _sender = sender;

    [HttpGet("error-taxonomy")]
    [ProducesResponseType(typeof(ErrorTaxonomyDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ErrorTaxonomy(CancellationToken ct) =>
        Ok(await _sender.Send(new GetErrorTaxonomyQuery(CurrentUserId), ct));

    [HttpGet("subjects/{subjectId:int}/trends")]
    [ProducesResponseType(typeof(List<TopicTrendDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Trends([FromRoute] int subjectId, CancellationToken ct) =>
        Ok(await _sender.Send(new GetTopicTrendQuery(subjectId), ct));

    [HttpGet("subjects/{subjectId:int}/hot-topics")]
    [ProducesResponseType(typeof(List<HotTopicDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> HotTopics([FromRoute] int subjectId, [FromQuery] int limit = 10, CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetHotTopicsQuery(subjectId, limit), ct));

    [HttpGet("subjects/{subjectId:int}/overdue-topics")]
    [ProducesResponseType(typeof(List<OverdueTopicDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> OverdueTopics([FromRoute] int subjectId, [FromQuery] int limit = 10, CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetOverdueTopicsQuery(subjectId, limit), ct));

    [HttpGet("subjects/{subjectId:int}/question-models")]
    [ProducesResponseType(typeof(PagedResult<QuestionModelDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> QuestionModels(
        [FromRoute] int subjectId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetQuestionModelsQuery(subjectId, page, pageSize), ct));
}
