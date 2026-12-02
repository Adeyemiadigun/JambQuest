namespace JamQuest.Application.Features.Attempts.Queries;

public record GetDashboardQuery(int UserId, int? SubjectId = null, int? TopicId = null) : IRequest<DashboardDto>;

public class GetDashboardQueryHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
{
    private readonly IUserStreakRepository _streakRepository;
    private readonly IAttemptRepository _attemptRepository;
    private readonly ITopicMasteryRepository _masteryRepository;
    private readonly ISubjectRepository _subjectRepository;
    private readonly ITopicPrerequisiteRepository _prerequisiteRepository;
    private readonly IAttemptErrorTagRepository _errorTagRepository;

    public GetDashboardQueryHandler(
        IUserStreakRepository streakRepository,
        IAttemptRepository attemptRepository,
        ITopicMasteryRepository masteryRepository,
        ISubjectRepository subjectRepository,
        ITopicPrerequisiteRepository prerequisiteRepository,
        IAttemptErrorTagRepository errorTagRepository)
    {
        _streakRepository = streakRepository;
        _attemptRepository = attemptRepository;
        _masteryRepository = masteryRepository;
        _subjectRepository = subjectRepository;
        _prerequisiteRepository = prerequisiteRepository;
        _errorTagRepository = errorTagRepository;
    }

    public async Task<DashboardDto> Handle(GetDashboardQuery query, CancellationToken ct)
    {
        if (query.TopicId.HasValue)
        {
            if (!query.SubjectId.HasValue)
                throw new BusinessRuleViolationException("InvalidFilter", "SubjectId is required when TopicId is supplied.");

            if (!await _subjectRepository.TopicBelongsToSubjectAsync(query.SubjectId.Value, query.TopicId.Value, ct))
                throw new BusinessRuleViolationException(
                    "InvalidTopic",
                    $"Topic {query.TopicId.Value} does not belong to subject {query.SubjectId.Value}.");
        }

        var streak = await _streakRepository.GetByUserIdReadOnlyAsync(query.UserId, ct);
        var masteries = await _masteryRepository.GetByUserIdAsync(query.UserId, ct);

        var filteredMetrics = await _attemptRepository.GetStudentMetricsAsync(query.UserId, query.SubjectId, query.TopicId, ct);
        var weakFoundations = await _prerequisiteRepository.GetWeakFoundationsAsync(query.UserId, ct);
        var errorTaxonomy = await _errorTagRepository.GetCategoryBreakdownAsync(query.UserId, ct);

        var weakTopics = masteries
            .Where(m => !m.IsMastered)
            .Select(m => m.Topic.Name)
            .ToList();

        return new DashboardDto(
            filteredMetrics.CurrentStreak,
            filteredMetrics.LongestStreak,
            filteredMetrics.TotalAttempts,
            filteredMetrics.AverageScore,
            masteries.Select(m => new MasteryItem(
                m.TopicId,
                m.Topic.Name,
                m.BestScore,
                m.Attempts,
                m.IsMastered
            )).ToList(),
            weakTopics,
            filteredMetrics.Subjects,
            filteredMetrics.Topics,
            filteredMetrics.TopStudyActions,
            filteredMetrics.QuestionTypeMetrics,
            weakFoundations,
            errorTaxonomy
        );
    }
}
