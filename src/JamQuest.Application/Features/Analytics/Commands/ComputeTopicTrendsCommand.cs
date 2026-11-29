namespace JamQuest.Application.Features.Analytics.Commands;

public record ComputeTopicTrendsCommand(int SubjectId) : IRequest<int>;

public class ComputeTopicTrendsCommandHandler : IRequestHandler<ComputeTopicTrendsCommand, int>
{
    private readonly IQuestionRepository _questionRepository;
    private readonly ITopicTrendRepository _trendRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ComputeTopicTrendsCommandHandler(
        IQuestionRepository questionRepository,
        ITopicTrendRepository trendRepository,
        IUnitOfWork unitOfWork)
    {
        _questionRepository = questionRepository;
        _trendRepository = trendRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<int> Handle(ComputeTopicTrendsCommand command, CancellationToken ct)
    {
        var questions = await _questionRepository.GetBySubjectIdAsync(command.SubjectId, ct);
        var datedQuestions = questions.Where(q => q.Year.HasValue).ToList();

        if (datedQuestions.Count == 0)
            throw new BusinessRuleViolationException(
                "NoDatedQuestions",
                "No questions with a year reference were found for this subject.");

        var totalYears = datedQuestions.Select(q => q.Year!.Value).Distinct().Count();

        var yearsAppearedBySubtopic = datedQuestions
            .GroupBy(q => (q.Subtopic.TopicId, q.SubtopicId))
            .ToDictionary(
                g => g.Key,
                g => g.Select(q => q.Year!.Value).Distinct().Count());

        var trends = datedQuestions
            .GroupBy(q => new
            {
                q.Subtopic.TopicId,
                q.SubtopicId,
                Year = q.Year!.Value
            })
            .Select(g =>
            {
                var yearsAppeared = yearsAppearedBySubtopic[(g.Key.TopicId, g.Key.SubtopicId)];
                var recurrenceRate = Math.Round((double)yearsAppeared / totalYears * 100, 2);

                return new TopicTrend(
                    command.SubjectId,
                    g.Key.TopicId,
                    g.Key.SubtopicId,
                    g.Key.Year,
                    g.Count(),
                    recurrenceRate);
            })
            .ToList();

        await _unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await _trendRepository.DeleteBySubjectIdAsync(command.SubjectId, token);
            await _trendRepository.AddRangeAsync(trends, token);
            await _unitOfWork.SaveChangesAsync(token);
        }, ct);

        return trends.Count;
    }
}
