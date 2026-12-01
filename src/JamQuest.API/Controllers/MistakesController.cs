using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Mistakes.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/mistakes")]
[Authorize]
public sealed class MistakesController : JamQuestControllerBase
{
    private readonly ISender _sender;

    public MistakesController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<MistakeBankItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(
        [FromQuery] string status = "active",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetMistakesQuery(CurrentUserId, status, page, pageSize), ct));

    [HttpGet("count")]
    [ProducesResponseType(typeof(MistakeBankCountsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Count(CancellationToken ct = default) =>
        Ok(await _sender.Send(new GetMistakeCountsQuery(CurrentUserId), ct));
}
