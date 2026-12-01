using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Questions.Commands;
using JamQuest.Application.Features.Questions.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/admin/questions")]
[Authorize(Policy = "Admin")]
[EnableRateLimiting("admin-upload")]
public class AdminQuestionsController : ControllerBase
{
    private const long MaxUploadBytes = 6 * 1024 * 1024; // 5 MB image + multipart overhead

    private readonly ISender _sender;

    public AdminQuestionsController(ISender sender) => _sender = sender;

    /// <summary>Look up questions by exam reference or question text before attaching media.</summary>
    [HttpGet("lookup")]
    [ProducesResponseType(typeof(List<AdminQuestionSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Lookup(
        [FromQuery] string? examReference,
        [FromQuery] string? search,
        [FromQuery] int limit = 20,
        CancellationToken ct = default) =>
        Ok(await _sender.Send(new LookupAdminQuestionsQuery(examReference, search, limit), ct));

    /// <summary>Upload an image for an existing question. Re-uploading replaces the previous image.</summary>
    [HttpPost("{questionId:int}/image")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AttachImage([FromRoute] int questionId, IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            return Problem(
                title: "Invalid file upload",
                detail: "A non-empty image file is required.",
                statusCode: StatusCodes.Status400BadRequest,
                type: "https://jamquest.app/problems/invalid-file");
        }

        await using var stream = file.OpenReadStream();
        var url = await _sender.Send(
            new AttachQuestionImageCommand(questionId, stream, file.FileName, file.ContentType),
            ct);

        return Ok(new { ImageUrl = url });
    }

    /// <summary>Remove the image reference from a question. The stored asset is left intact.</summary>
    [HttpDelete("{questionId:int}/image")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DetachImage([FromRoute] int questionId, CancellationToken ct)
    {
        await _sender.Send(new DetachQuestionImageCommand(questionId), ct);
        return NoContent();
    }
}
