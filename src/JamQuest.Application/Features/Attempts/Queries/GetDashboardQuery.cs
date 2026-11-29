namespace JamQuest.Application.Features.Attempts.Queries;

public record GetDashboardQuery(int UserId) : IRequest<DashboardDto>;

public class GetDashboardQueryHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
{
    private readonly IUserStreakRepository _streakRepository;
    private readonly IAttemptRepository _attemptRepository;
    private readonly ISubtopicMasteryRepository _masteryRepository;

    public GetDashboardQueryHandler(
        IUserStreakRepository streakRepository,
        IAttemptRepository attemptRepository,
        ISubtopicMasteryRepository masteryRepository)
    {
        _streakRepository = streakRepository;
        _attemptRepository = attemptRepository;
        _masteryRepository = masteryRepository;
    }

    public async Task<DashboardDto> Handle(GetDashboardQuery query, CancellationToken ct)
    {
        var streak = await _streakRepository.GetByUserIdAsync(query.UserId, ct);
        var attempts = await _attemptRepository.GetByUserIdAsync(query.UserId, ct);
        var masteries = await _masteryRepository.GetByUserIdAsync(query.UserId, ct);

        var avg = attempts.Count > 0
            ? Math.Round(attempts.Average(a => a.Percentage), 1)
            : 0;

        var weakTopics = masteries
            .Where(m => !m.IsMastered)
            .Select(m => m.Subtopic.Name)
            .ToList();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return new DashboardDto(
            streak?.GetEffectiveCurrentStreak(today) ?? 0,
            streak?.LongestStreak ?? 0,
            attempts.Count,
            avg,
            masteries.Select(m => new MasteryItem(
                m.SubtopicId,
                m.Subtopic.Name,
                m.BestScore,
                m.Attempts,
                m.IsMastered
            )).ToList(),
            weakTopics
        );
    }
}
