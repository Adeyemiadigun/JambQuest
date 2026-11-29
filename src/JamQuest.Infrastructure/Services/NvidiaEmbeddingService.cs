using JamQuest.Domain.Services;
using System.Text;
using System.Text.Json;

namespace JamQuest.Infrastructure.Services;

public class NvidiaEmbeddingService : IAiEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly string _baseUrl;

    public NvidiaEmbeddingService(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _apiKey = config["Nvidia:ApiKey"]
            ?? Environment.GetEnvironmentVariable("NVIDIA_API_KEY")
            ?? string.Empty;
        _model = config["Nvidia:EmbeddingModel"] ?? "nvidia/nv-embedqa-e5-v5";
        _baseUrl = config["Nvidia:BaseUrl"] ?? "https://integrate.api.nvidia.com/v1";
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        var results = await GenerateEmbeddingsBatchAsync(new[] { (0, text) }, ct);
        return results[0];
    }

    public async Task<Dictionary<int, float[]>> GenerateEmbeddingsBatchAsync(
        IEnumerable<(int id, string text)> items,
        CancellationToken ct = default)
    {
        var result = new Dictionary<int, float[]>();

        // Process in batches of 10 to avoid large request payloads
        var batch = items.ToList();
        for (int i = 0; i < batch.Count; i += 10)
        {
            var batchItems = batch.Skip(i).Take(10).ToList();
            var embeddings = await CallEmbeddingsApiAsync(batchItems, ct);
            foreach (var emb in embeddings)
                result[emb.Item1] = emb.Item2;
        }

        return result;
    }

    public double CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length)
            throw new ArgumentException("Embedding vectors must have the same length.");

        double dotProduct = 0;
        double normA = 0;
        double normB = 0;

        for (int i = 0; i < a.Length; i++)
        {
            dotProduct += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }

        if (normA == 0 || normB == 0) return 0;
        return dotProduct / (Math.Sqrt(normA) * Math.Sqrt(normB));
    }

    private async Task<List<(int id, float[] embedding)>> CallEmbeddingsApiAsync(
        List<(int id, string text)> items,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
            throw new InvalidOperationException(
                "NVIDIA API key is not configured. Set Nvidia:ApiKey or the NVIDIA_API_KEY environment variable.");

        var request = new
        {
            input = items.Select(x => x.text).ToList(),
            model = _model,
            input_type = "passage"
        };

        var json = System.Text.Json.JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");

        _httpClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _apiKey);

        var response = await _httpClient.PostAsync($"{_baseUrl}/embeddings", content, ct);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(ct);
        var doc = JsonDocument.Parse(responseJson);

        var results = new List<(int id, float[] embedding)>();
        var dataArray = doc.RootElement.GetProperty("data");

        for (int i = 0; i < dataArray.GetArrayLength(); i++)
        {
            var item = dataArray[i];
            var index = item.GetProperty("index").GetInt32();
            var embedding = item.GetProperty("embedding")
                .EnumerateArray()
                .Select(x => x.GetSingle())
                .ToArray();

            results.Add((items[index].id, embedding));
        }

        return results;
    }
}
