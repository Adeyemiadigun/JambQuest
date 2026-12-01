using System.Text.Json;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.QuestionBank.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/admin/question-bank")]
[Authorize(Policy = "CanUploadQuestions")]
[EnableRateLimiting("admin-upload")]
public class AdminQuestionBankController : ControllerBase
{
    private const long MaxUploadBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    private readonly ISender _sender;

    public AdminQuestionBankController(ISender sender) => _sender = sender;

    [HttpPost("import")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Import([FromBody] QuestionBankImportDto bank, CancellationToken ct) =>
        Ok(new { Imported = await _sender.Send(new ImportQuestionBankCommand(bank), ct) });

    [HttpPost("upload")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            return Problem(
                title: "Invalid file upload",
                detail: "A non-empty JSON file is required.",
                statusCode: StatusCodes.Status400BadRequest,
                type: "https://jamquest.app/problems/invalid-file");
        }

        if (!Path.GetExtension(file.FileName).Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            return Problem(
                title: "Invalid file type",
                detail: "Only .json question bank files are supported.",
                statusCode: StatusCodes.Status400BadRequest,
                type: "https://jamquest.app/problems/invalid-file");
        }

        await using var stream = file.OpenReadStream();
        var bank = await JsonSerializer.DeserializeAsync<QuestionBankImportDto>(stream, JsonOptions, ct);
        if (bank is null)
        {
            return Problem(
                title: "Invalid JSON payload",
                detail: "The uploaded file could not be parsed as a question bank.",
                statusCode: StatusCodes.Status400BadRequest,
                type: "https://jamquest.app/problems/invalid-json");
        }

        return Ok(new { Imported = await _sender.Send(new ImportQuestionBankCommand(bank), ct) });
    }
}
