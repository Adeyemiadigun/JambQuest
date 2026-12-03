using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace JamQuest.Infrastructure.Services;

public class NvidiaEmbeddingService : IAiEmbeddingService
{
    private const int MaxRetries = 3;
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly string _baseUrl;
    private readonly ILogger<NvidiaEmbeddingService> _logger;

    public NvidiaEmbeddingService(
        HttpClient httpClient,
        IOptions<NvidiaOptions> options,
        ILogger<NvidiaEmbeddingService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        var config = options.Value;
        _apiKey = !string.IsNullOrWhiteSpace(config.ApiKey)
            ? config.ApiKey.Trim()
            : Environment.GetEnvironmentVariable("NVIDIA_API_KEY")?.Trim() ?? string.Empty;
        _model = string.IsNullOrWhiteSpace(config.EmbeddingModel) ? "nvidia/nemotron-3.5-embed-1b" : config.EmbeddingModel.Trim();
        _baseUrl = (string.IsNullOrWhiteSpace(config.BaseUrl) ? "https://integrate.api.nvidia.com/v1" : config.BaseUrl).TrimEnd('/');
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        var results = await GenerateEmbeddingsBatchAsync([(0, text)], ct);
        return results[0];
    }

    public async Task<Dictionary<int, float[]>> GenerateEmbeddingsBatchAsync(
        IEnumerable<(int id, string text)> items,
        CancellationToken ct = default)
    {
        var result = new Dictionary<int, float[]>();

        var batch = items.ToList();
        for (int i = 0; i < batch.Count; i += 10)
        {
            var batchItems = batch.Skip(i).Take(10).ToList();
            var embeddings = await CallEmbeddingsApiAsync(batchItems, ct);
            foreach (var (id, embedding) in embeddings)
                result[id] = embedding;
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
            throw new InvalidOperationException("NVIDIA API key is not configured. Set Nvidia:ApiKey or NVIDIA_API_KEY.");

        var payload = new
        {
            input = items.Select(x => x.text).ToList(),
            model = _model,
            input_type = "passage",
            encoding_format = "float",
            truncate = "END"
        };

        var json = JsonSerializer.Serialize(payload);
        var endpoint = $"{_baseUrl}/embeddings";

        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                using var response = await _httpClient.SendAsync(request, ct);

                if (IsTransientStatus(response.StatusCode) && attempt <= MaxRetries)
                {
                    var delay = GetRetryDelay(response, attempt);
                    _logger.LogWarning(
                        "NVIDIA embeddings request returned {StatusCode} on attempt {Attempt}/{MaxAttempts}. Retrying in {DelayMs:F0}ms.",
                        (int)response.StatusCode, attempt, MaxRetries, delay.TotalMilliseconds);
                    await Task.Delay(delay, ct);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync(ct);
                    var detail = string.IsNullOrWhiteSpace(errorBody)
                        ? string.Empty
                        : $" Detail: {(errorBody.Length > 500 ? errorBody[..500] : errorBody)}";

                    throw new HttpRequestException(
                        $"NVIDIA embeddings API returned {(int)response.StatusCode} ({response.StatusCode}) for model '{_model}'.{detail}",
                        inner: null,
                        statusCode: response.StatusCode);
                }

                var responseJson = await response.Content.ReadAsStringAsync(ct);
                using var doc = JsonDocument.Parse(responseJson);

                var results = new List<(int id, float[] embedding)>(items.Count);
                var dataArray = doc.RootElement.GetProperty("data");

                for (int i = 0; i < dataArray.GetArrayLength(); i++)
                {
                    var item = dataArray[i];
                    var index = item.GetProperty("index").GetInt32();
                    if (index < 0 || index >= items.Count)
                        throw new InvalidOperationException($"NVIDIA embeddings response returned out-of-range index {index}.");

                    var embedding = item.GetProperty("embedding")
                        .EnumerateArray()
                        .Select(x => x.GetSingle())
                        .ToArray();

                    results.Add((items[index].id, embedding));
                }

                return results;
            }
            catch (Exception ex) when (attempt <= MaxRetries && IsRetryableException(ex, ct))
            {
                var delay = ComputeJitteredBackoff(attempt);
                _logger.LogWarning(
                    ex,
                    "Transient error calling NVIDIA embeddings on attempt {Attempt}/{MaxAttempts}. Retrying in {DelayMs:F0}ms.",
                    attempt, MaxRetries, delay.TotalMilliseconds);
                await Task.Delay(delay, ct);
            }
        }
    }

    private static bool IsRetryableException(Exception ex, CancellationToken callerToken) =>
        (ex is HttpRequestException httpEx && (httpEx.StatusCode is null || IsTransientStatus(httpEx.StatusCode.Value)))
        || (ex is TaskCanceledException && !callerToken.IsCancellationRequested);

    private static bool IsTransientStatus(HttpStatusCode statusCode) =>
        statusCode == HttpStatusCode.TooManyRequests ||
        statusCode == HttpStatusCode.RequestTimeout ||
        (int)statusCode >= 500;

    private static TimeSpan GetRetryDelay(HttpResponseMessage response, int attempt)
    {
        if (response.Headers.RetryAfter?.Delta is TimeSpan delta && delta > TimeSpan.Zero && delta <= TimeSpan.FromSeconds(30))
            return delta;

        return ComputeJitteredBackoff(attempt);
    }

    private static TimeSpan ComputeJitteredBackoff(int attempt) =>
        TimeSpan.FromMilliseconds((250 * Math.Pow(2, attempt)) + Random.Shared.Next(50, 250));
}
