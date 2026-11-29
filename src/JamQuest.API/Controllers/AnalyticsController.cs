using JamQuest.Application.Features.Analytics.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/analytics")]
[Authorize]
public class AnalyticsController : ControllerBase
{
    private readonly ISender _sender;

    public AnalyticsController(ISender sender) => _sender = sender;

    [HttpGet("subjects/{subjectId:int}/trends")]
    public async Task<IActionResult> Trends([FromRoute] int subjectId, CancellationToken ct) =>
        Ok(await _sender.Send(new GetTopicTrendQuery(subjectId), ct));

    [HttpGet("subjects/{subjectId:int}/hot-topics")]
    public async Task<IActionResult> HotTopics([FromRoute] int subjectId, [FromQuery] int limit = 10, CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetHotTopicsQuery(subjectId, limit), ct));

    [HttpGet("subjects/{subjectId:int}/overdue-topics")]
    public async Task<IActionResult> OverdueTopics([FromRoute] int subjectId, [FromQuery] int limit = 10, CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetOverdueTopicsQuery(subjectId, limit), ct));

    [HttpGet("subjects/{subjectId:int}/question-models")]
    public async Task<IActionResult> QuestionModels([FromRoute] int subjectId, CancellationToken ct) =>
        Ok(await _sender.Send(new GetQuestionModelsQuery(subjectId), ct));
}
