using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using JamQuest.Application.Interfaces;
using JamQuest.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JamQuest.Infrastructure.Services;

public class CloudinaryImageStorageService : IImageStorageService
{
    private const int MaxRetries = 3;
    private const long MaxUploadBytes = 5 * 1024 * 1024;

    private readonly HttpClient _httpClient;
    private readonly ILogger<CloudinaryImageStorageService> _logger;
    private readonly string _cloudName;
    private readonly string _apiKey;
    private readonly string _apiSecret;
    private readonly string _folder;

    public CloudinaryImageStorageService(
        HttpClient httpClient,
        IOptions<CloudinaryOptions> options,
        ILogger<CloudinaryImageStorageService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        var config = options.Value;
        _cloudName = config.CloudName?.Trim() ?? string.Empty;
        _apiKey = config.ApiKey?.Trim() ?? string.Empty;
        _apiSecret = config.ApiSecret?.Trim() ?? string.Empty;
        _folder = string.IsNullOrWhiteSpace(config.Folder)
            ? "jamquest/questions"
            : config.Folder.Trim().Trim('/');
    }

    public async Task<StoredImage> UploadImageAsync(
        Stream content,
        string fileName,
        string contentType,
        string publicId,
        CancellationToken ct = default)
    {
        EnsureConfigured();

        if (string.IsNullOrWhiteSpace(publicId))
            throw new ArgumentException("A public ID is required.", nameof(publicId));

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var fullPublicId = BuildPublicId(publicId);

        var signatureParameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["invalidate"] = "true",
            ["overwrite"] = "true",
            ["public_id"] = fullPublicId,
            ["timestamp"] = timestamp
        };
        var signature = ComputeSignature(signatureParameters, _apiSecret);

        var endpoint = $"https://api.cloudinary.com/v1_1/{Uri.EscapeDataString(_cloudName)}/image/upload";

        var imageBytes = await ReadBoundedBytesAsync(content, ct);

        for (var attempt = 1; ; attempt++)
        {
            using var form = new MultipartFormDataContent();
            var fileContent = new StreamContent(new MemoryStream(imageBytes));
            if (!string.IsNullOrWhiteSpace(contentType))
                fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);

            form.Add(fileContent, "file", string.IsNullOrWhiteSpace(fileName) ? "question-image" : fileName);
            form.Add(new StringContent(_apiKey), "api_key");
            form.Add(new StringContent(timestamp), "timestamp");
            form.Add(new StringContent(fullPublicId), "public_id");
            form.Add(new StringContent("true"), "overwrite");
            form.Add(new StringContent("true"), "invalidate");
            form.Add(new StringContent(signature), "signature");

            try
            {
                using var response = await _httpClient.PostAsync(endpoint, form, ct);
                var responseBody = await response.Content.ReadAsStringAsync(ct);

                if (IsTransientStatus(response.StatusCode) && attempt <= MaxRetries)
                {
                    var delay = ComputeJitteredBackoff(attempt);
                    _logger.LogWarning(
                        "Cloudinary upload returned {StatusCode} on attempt {Attempt}/{MaxAttempts}. Retrying in {DelayMs:F0}ms.",
                        (int)response.StatusCode, attempt, MaxRetries, delay.TotalMilliseconds);
                    await Task.Delay(delay, ct);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError(
                        "Cloudinary upload failed with {StatusCode}: {Response}",
                        (int)response.StatusCode, Truncate(responseBody, 500));
                    throw new InvalidOperationException(
                        $"Image storage rejected the upload with status {(int)response.StatusCode}.");
                }

                using var document = JsonDocument.Parse(responseBody);
                var root = document.RootElement;
                var secureUrl = root.TryGetProperty("secure_url", out var secureUrlElement)
                    ? secureUrlElement.GetString()
                    : null;
                var storedPublicId = root.TryGetProperty("public_id", out var publicIdElement)
                    ? publicIdElement.GetString()
                    : fullPublicId;

                if (string.IsNullOrWhiteSpace(secureUrl))
                    throw new InvalidOperationException("Image storage returned no URL.");

                return new StoredImage(secureUrl, storedPublicId ?? fullPublicId);
            }
            catch (Exception ex) when (attempt <= MaxRetries && IsRetryableException(ex, ct))
            {
                var delay = ComputeJitteredBackoff(attempt);
                _logger.LogWarning(
                    ex,
                    "Transient error calling Cloudinary on attempt {Attempt}/{MaxAttempts}. Retrying in {DelayMs:F0}ms.",
                    attempt, MaxRetries, delay.TotalMilliseconds);
                await Task.Delay(delay, ct);
            }
        }
    }

    internal static string ComputeSignature(IReadOnlyDictionary<string, string> parameters, string apiSecret)
    {
        var toSign = string.Join(
            "&",
            parameters
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => $"{pair.Key}={pair.Value}"));

        var hash = SHA1.HashData(Encoding.UTF8.GetBytes(toSign + apiSecret));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static async Task<byte[]> ReadBoundedBytesAsync(Stream content, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        long total = 0;

        while (true)
        {
            var read = await content.ReadAsync(chunk, ct);
            if (read == 0) break;

            total += read;
            if (total > MaxUploadBytes)
                throw new InvalidOperationException($"Image exceeds maximum allowed size of {MaxUploadBytes} bytes.");

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    private string BuildPublicId(string publicId)
    {
        var normalized = publicId.Trim().Trim('/');
        return string.IsNullOrWhiteSpace(_folder) ? normalized : $"{_folder}/{normalized}";
    }

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(_cloudName) ||
            string.IsNullOrWhiteSpace(_apiKey) ||
            string.IsNullOrWhiteSpace(_apiSecret))
        {
            throw new InvalidOperationException(
                "Cloudinary is not configured. Set Cloudinary:CloudName, Cloudinary:ApiKey, and Cloudinary:ApiSecret via environment variables or user secrets.");
        }
    }

    private static bool IsRetryableException(Exception ex, CancellationToken callerToken) =>
        ex is HttpRequestException || (ex is TaskCanceledException && !callerToken.IsCancellationRequested);

    private static bool IsTransientStatus(HttpStatusCode statusCode) =>
        statusCode == HttpStatusCode.TooManyRequests ||
        statusCode == HttpStatusCode.RequestTimeout ||
        (int)statusCode >= 500;

    private static TimeSpan ComputeJitteredBackoff(int attempt) =>
        TimeSpan.FromMilliseconds((250 * Math.Pow(2, attempt)) + Random.Shared.Next(50, 250));

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
