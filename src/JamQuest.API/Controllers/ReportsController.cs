using JamQuest.Application.DTOs;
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
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Report(
        [FromRoute] int questionId,
        [FromBody] ReportQuestionRequest request,
        CancellationToken ct)
    {
        await _sender.Send(new ReportQuestionCommand(CurrentUserId, questionId, request.Reason, request.Description), ct);
        return NoContent();
    }
}
