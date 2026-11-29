using JamQuest.Application.Features.Reports.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize]
public class ReportsController : JamQuestControllerBase
{
    private readonly ISender _sender;

    public ReportsController(ISender sender) => _sender = sender;

    [HttpPost("questions/{questionId:int}")]
    public async Task<IActionResult> Report(
        [FromRoute] int questionId,
        [FromQuery] string reason,
        [FromQuery] string? description,
        CancellationToken ct)
    {
        await _sender.Send(new ReportQuestionCommand(CurrentUserId, questionId, reason, description), ct);
        return NoContent();
    }
}
