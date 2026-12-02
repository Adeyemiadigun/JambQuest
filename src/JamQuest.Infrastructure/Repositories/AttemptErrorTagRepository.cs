using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class AttemptErrorTagRepository : Repository<AttemptAnswerErrorTag>, IAttemptErrorTagRepository
{
    public AttemptErrorTagRepository(AppDbContext db) : base(db) { }

    public override Task AddAsync(AttemptAnswerErrorTag tag, CancellationToken ct = default) =>
        Db.AttemptAnswerErrorTags.AddAsync(tag, ct).AsTask();

    public Task<AttemptAnswerErrorTag?> GetAsync(int attemptAnswerId, int userId, CancellationToken ct = default) =>
        Db.AttemptAnswerErrorTags
            .FirstOrDefaultAsync(t => t.AttemptAnswerId == attemptAnswerId && t.UserId == userId, ct);

    public async Task<ErrorTaxonomyDto> GetCategoryBreakdownAsync(int userId, CancellationToken ct = default)
    {
        var counts = await Db.AttemptAnswerErrorTags
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .GroupBy(t => t.Category)
            .Select(g => new { Category = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var analysis = ErrorTaxonomy.Analyze(
            counts.Select(c => new ErrorCategoryCount(c.Category, c.Count)));

        return new ErrorTaxonomyDto(
            analysis.TotalTagged,
            analysis.HasSufficientData,
            analysis.Primary is { } primary ? ToDto(primary) : null,
            analysis.Categories.Select(ToDto).ToList());
    }

    private static ErrorCategoryShareDto ToDto(ErrorCategoryInsight insight) =>
        new(
            insight.Category,
            insight.Label,
            insight.Count,
            insight.Share,
            insight.Advice);
}
