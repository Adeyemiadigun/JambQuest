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

    [HttpGet("metrics/score-trend")]
    [ProducesResponseType(typeof(MetricTrendResponse<ScoreTrendDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ScoreTrend(
        [FromQuery] int? subjectId,
        [FromQuery] int? topicId,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] string granularity = "day",
        [FromQuery] string attemptType = "practice",
        [FromQuery] string outcome = "all",
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetScoreTrendQuery(CurrentUserId, subjectId, topicId, fromUtc, toUtc, granularity, attemptType, outcome), ct));

    [HttpGet("metrics/attempt-volume")]
    [ProducesResponseType(typeof(MetricTrendResponse<AttemptVolumeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AttemptVolume(
        [FromQuery] int? subjectId,
        [FromQuery] int? topicId,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] string granularity = "day",
        [FromQuery] string attemptType = "practice",
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetAttemptVolumeQuery(CurrentUserId, subjectId, topicId, fromUtc, toUtc, granularity, attemptType), ct));

    [HttpGet("metrics/accuracy-trend")]
    [ProducesResponseType(typeof(MetricTrendResponse<AccuracyTrendDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AccuracyTrend(
        [FromQuery] int? subjectId,
        [FromQuery] int? topicId,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] string granularity = "day",
        [FromQuery] string attemptType = "practice",
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetAccuracyTrendQuery(CurrentUserId, subjectId, topicId, fromUtc, toUtc, granularity, attemptType), ct));

    [HttpGet("metrics/study-time")]
    [ProducesResponseType(typeof(MetricTrendResponse<StudyTimeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> StudyTime(
        [FromQuery] int? subjectId,
        [FromQuery] int? topicId,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] string granularity = "day",
        [FromQuery] string attemptType = "practice",
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetStudyTimeQuery(CurrentUserId, subjectId, topicId, fromUtc, toUtc, granularity, attemptType), ct));

    [HttpGet("metrics/mastery-by-topic")]
    [ProducesResponseType(typeof(MasteryByTopicResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> MasteryByTopic(
        [FromQuery] int? subjectId,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetMasteryByTopicQuery(CurrentUserId, subjectId, fromUtc, toUtc), ct));
}
