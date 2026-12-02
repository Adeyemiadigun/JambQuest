using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Syllabus.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/syllabus")]
[Authorize]
public class SyllabusController : ControllerBase
{
    private readonly ISender _sender;

    public SyllabusController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(List<SubjectDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        Ok(await _sender.Send(new GetSyllabusQuery(), ct));
}
