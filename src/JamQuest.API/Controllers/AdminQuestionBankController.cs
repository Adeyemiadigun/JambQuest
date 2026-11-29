using JamQuest.Application.DTOs;
using JamQuest.Application.Features.QuestionBank.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace JamQuest.API.Controllers;

[ApiController]
[Route("api/v1/admin/question-bank")]
[Authorize(Policy = "Admin")]
public class AdminQuestionBankController : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    private readonly ISender _sender;

    public AdminQuestionBankController(ISender sender) => _sender = sender;

    [HttpPost("import")]
    public async Task<IActionResult> Import([FromBody] QuestionBankImportDto bank, CancellationToken ct) =>
        Ok(new { Imported = await _sender.Send(new ImportQuestionBankCommand(bank), ct) });

    [HttpPost("upload")]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest("A non-empty JSON file is required.");

        await using var stream = file.OpenReadStream();
        var bank = await JsonSerializer.DeserializeAsync<QuestionBankImportDto>(stream, JsonOptions, ct);
        if (bank is null)
            return BadRequest("The uploaded file could not be parsed.");

        return Ok(new { Imported = await _sender.Send(new ImportQuestionBankCommand(bank), ct) });
    }
}
