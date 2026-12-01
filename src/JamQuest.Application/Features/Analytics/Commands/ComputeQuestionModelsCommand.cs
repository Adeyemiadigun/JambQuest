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
        var clusters = new List<ClusterAccumulator>();

        for (var index = 0; index < count; index++)
        {
            if (!embeddings.TryGetValue(index, out var vector)) continue;

            ClusterAccumulator? bestCluster = null;
            var bestSimilarity = double.NegativeInfinity;

            foreach (var cluster in clusters)
            {
                if (vector.Length != cluster.Centroid.Length)
                    throw new BusinessRuleViolationException("EmbeddingMismatch", "Embedding vectors must have the same length.");

                var similarity = _embeddingService.CosineSimilarity(cluster.Centroid, vector);
                if (similarity >= threshold && similarity > bestSimilarity)
                {
                    bestSimilarity = similarity;
                    bestCluster = cluster;
                }
            }

            if (bestCluster is null)
                clusters.Add(new ClusterAccumulator(index, vector));
            else
                bestCluster.Add(index, vector);
        }

        return clusters.Select(c => c.Indices).ToList();
    }

    private sealed class ClusterAccumulator
    {
        private readonly float[] _sum;
        public List<int> Indices { get; }
        public float[] Centroid { get; }

        public ClusterAccumulator(int firstIndex, float[] firstVector)
        {
            Indices = [firstIndex];
            _sum = new float[firstVector.Length];
            Centroid = new float[firstVector.Length];
            Array.Copy(firstVector, _sum, firstVector.Length);
            Array.Copy(firstVector, Centroid, firstVector.Length);
        }

        public void Add(int index, float[] vector)
        {
            Indices.Add(index);
            var count = Indices.Count;
            for (var i = 0; i < vector.Length; i++)
            {
                _sum[i] += vector[i];
                Centroid[i] = _sum[i] / count;
            }
        }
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
