using System.Text.Json;
using System.Text.RegularExpressions;

namespace JamQuest.Application.Features.Analytics.Commands;

public record ComputeQuestionModelsCommand(int SubjectId, double SimilarityThreshold = 0.82) : IRequest<int>;

public class ComputeQuestionModelsCommandHandler : IRequestHandler<ComputeQuestionModelsCommand, int>
{
    private readonly IQuestionRepository _questionRepository;
    private readonly IQuestionModelRepository _modelRepository;
    private readonly IAiEmbeddingService _embeddingService;
    private readonly IUnitOfWork _unitOfWork;

    public ComputeQuestionModelsCommandHandler(
        IQuestionRepository questionRepository,
        IQuestionModelRepository modelRepository,
        IAiEmbeddingService embeddingService,
        IUnitOfWork unitOfWork)
    {
        _questionRepository = questionRepository;
        _modelRepository = modelRepository;
        _embeddingService = embeddingService;
        _unitOfWork = unitOfWork;
    }

    public async Task<int> Handle(ComputeQuestionModelsCommand command, CancellationToken ct)
    {
        if (command.SimilarityThreshold <= 0 || command.SimilarityThreshold > 1)
            throw new BusinessRuleViolationException("InvalidThreshold", "Similarity threshold must be between 0 and 1.");

        var questions = (await _questionRepository.GetBySubjectIdAsync(command.SubjectId, ct))
            .Where(q => q.Year.HasValue && !string.IsNullOrWhiteSpace(q.QuestionText))
            .OrderBy(q => q.Year)
            .ThenBy(q => q.Id)
            .ToList();

        if (questions.Count == 0)
            throw new BusinessRuleViolationException("NoDatedQuestions", "No dated questions were found for this subject.");

        var embeddings = await _embeddingService.GenerateEmbeddingsBatchAsync(
            questions.Select((question, index) => (id: index, text: question.QuestionText)),
            ct);

        var clusters = Cluster(questions.Count, embeddings, command.SimilarityThreshold);
        var models = new List<QuestionModel>();

        foreach (var cluster in clusters)
        {
            var clusterQuestions = cluster.Select(index => questions[index]).ToList();
            var years = clusterQuestions.Select(q => q.Year!.Value).Distinct().OrderBy(year => year).ToList();
            if (clusterQuestions.Count < 2 || years.Count < 2) continue;

            var averageGap = years.Count > 1
                ? years.Zip(years.Skip(1), (previous, next) => next - previous).Average()
                : 0;
            var difficultyProfile = BuildDifficultyProfile(clusterQuestions);
            var topicName = clusterQuestions[0].Subtopic?.Topic?.Name ?? "Unknown topic";
            var modelName = Truncate($"{topicName}: {clusterQuestions[0].QuestionText}", 200);
            var description = Truncate(
                $"Recurring question pattern in {topicName}; seen in {years.Count} exam years ({string.Join(", ", years)}).",
                1000);

            var model = new QuestionModel(command.SubjectId, modelName, description, years[0], years[^1], averageGap, difficultyProfile);
            model.UpdateStats(clusterQuestions.Count, years[0], years[^1], averageGap, difficultyProfile);

            foreach (var question in clusterQuestions)
            {
                model.Instances.Add(new QuestionModelInstance(
                    model.Id,
                    question.Id,
                    question.Year!.Value,
                    DetermineVariation(clusterQuestions[0], question)));
            }

            models.Add(model);
        }

        await _unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await _modelRepository.DeleteBySubjectIdAsync(command.SubjectId, token);
            if (models.Count > 0)
                await _modelRepository.AddRangeAsync(models, token);
            await _unitOfWork.SaveChangesAsync(token);
        }, ct);

        return models.Count;
    }

    private List<List<int>> Cluster(int count, Dictionary<int, float[]> embeddings, double threshold)
    {
        var clusters = new List<List<int>>();

        for (var index = 0; index < count; index++)
        {
            if (!embeddings.TryGetValue(index, out var vector)) continue;

            var targetCluster = clusters.FirstOrDefault(cluster =>
                _embeddingService.CosineSimilarity(Centroid(cluster, embeddings), vector) >= threshold);

            if (targetCluster is null)
                clusters.Add(new List<int> { index });
            else
                targetCluster.Add(index);
        }

        return clusters;
    }

    private float[] Centroid(IReadOnlyList<int> cluster, Dictionary<int, float[]> embeddings)
    {
        var first = embeddings[cluster[0]];
        var centroid = new float[first.Length];

        foreach (var index in cluster)
        {
            var vector = embeddings[index];
            if (vector.Length != centroid.Length)
                throw new BusinessRuleViolationException("EmbeddingMismatch", "Embedding vectors must have the same length.");

            for (var dimension = 0; dimension < vector.Length; dimension++)
                centroid[dimension] += vector[dimension];
        }

        for (var dimension = 0; dimension < centroid.Length; dimension++)
            centroid[dimension] /= cluster.Count;

        return centroid;
    }

    private static string BuildDifficultyProfile(IReadOnlyCollection<Question> questions)
    {
        var distribution = questions
            .GroupBy(q => string.IsNullOrWhiteSpace(q.Difficulty) ? "unknown" : q.Difficulty.Trim().ToLowerInvariant())
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Count());

        return JsonSerializer.Serialize(distribution);
    }

    private static string DetermineVariation(Question baseline, Question candidate)
    {
        if (baseline.HasDiagram != candidate.HasDiagram) return "diagram";
        if (baseline.QuestionText.Equals(candidate.QuestionText, StringComparison.OrdinalIgnoreCase)) return "exact";

        var baselineNumbers = Regex.Replace(baseline.QuestionText, @"\d+", "#").Trim();
        var candidateNumbers = Regex.Replace(candidate.QuestionText, @"\d+", "#").Trim();
        if (Regex.IsMatch(candidate.QuestionText, @"\d") &&
            baselineNumbers.Equals(candidateNumbers, StringComparison.OrdinalIgnoreCase))
            return "numbers";

        return "reworded";
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : $"{value[..(maxLength - 3)]}...";
}
