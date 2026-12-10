using JamQuest.Application.DTOs;
using JamQuest.Application.Features.AdminStudents.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

/// <summary>
/// Read-only operator view of student usage and performance. Every route is
/// admin-gated and returns aggregates only: no password hashes, refresh tokens or
/// individual answer records leave the server.
/// </summary>
[ApiController]
[Route("api/v1/admin/students")]
[Authorize(Policy = "Admin")]
public class AdminStudentsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AdminStudentRowDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRoster(
        [FromQuery] string? search = null,
        [FromQuery] string status = "all",
        [FromQuery] string sort = "lastActive",
        [FromQuery] string direction = "desc",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default) =>
        Ok(await sender.Send(
            new GetAdminStudentRosterQuery(search, status, sort, direction, page, pageSize),
            ct));

    [HttpGet("engagement")]
    [ProducesResponseType(typeof(AdminStudentEngagementDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetEngagement(
        [FromQuery] int days = 30,
        CancellationToken ct = default) =>
        Ok(await sender.Send(new GetAdminStudentEngagementQuery(days), ct));

    [HttpGet("{userId:int}/summary")]
    [ProducesResponseType(typeof(AdminStudentSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSummary(
        [FromRoute] int userId,
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        CancellationToken ct = default) =>
        Ok(await sender.Send(new GetAdminStudentSummaryQuery(userId, fromUtc, toUtc), ct));
}
