using JamQuest.Application.Features.Reports.Commands;
using JamQuest.Application.Features.Reports.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/admin/reports")]
[Authorize(Policy = "CanViewReports")]
public class AdminReportsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<QuestionReportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOpen(CancellationToken ct) =>
        Ok(await sender.Send(new GetOpenQuestionReportsQuery(), ct));

    [HttpPost("{reportId:int}/{actionName}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Resolve(
        [FromRoute] int reportId,
        [FromRoute] string actionName,
        CancellationToken ct)
    {
        await sender.Send(new ResolveQuestionReportCommand(reportId, actionName), ct);
        return NoContent();
    }
}
