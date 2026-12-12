using System.Text.Json;
using System.Xml;
using JamQuest.Application.Interfaces;
using JamQuest.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JamQuest.Infrastructure.Services;

/// <summary>
/// YouTube Data API v3 implementation of <see cref="IYoutubeSearchService"/>:
/// searches videos, resolves duration/channel via the videos endpoint, drops
/// live streams and Shorts-length clips (under 60s), orders preferred
/// 180–1800s durations first (then search relevance) and keeps the top 3.
/// API key comes from options with a <c>YOUTUBE_API_KEY</c> environment fallback
/// (mirroring <see cref="GeminiStudyNoteAiService"/>). Video suggestions must
/// never block a note, so a missing key, quota/HTTP failures and malformed
/// responses return an empty list instead of throwing; caller cancellation
/// still propagates.
/// </summary>
public class YouTubeSearchService : IYoutubeSearchService
{
    private const string SearchEndpoint = "https://www.googleapis.com/youtube/v3/search";
    private const string VideosEndpoint = "https://www.googleapis.com/youtube/v3/videos";
    private const int MaxSearchResults = 8;
    private const int MaxCandidates = 3;
    private const int MaxQueryLength = 100;
    private const int MinDurationSeconds = 60;
    private const int PreferredMinDurationSeconds = 180;
    private const int PreferredMaxDurationSeconds = 1800;

    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly ILogger<YouTubeSearchService> _logger;

    public YouTubeSearchService(
        HttpClient httpClient,
        IOptions<AiStudyNotesOptions> options,
        ILogger<YouTubeSearchService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        var config = options.Value;
        _apiKey = !string.IsNullOrWhiteSpace(config.YouTubeApiKey)
            ? config.YouTubeApiKey.Trim()
            : Environment.GetEnvironmentVariable("YOUTUBE_API_KEY")?.Trim() ?? string.Empty;
    }

    public async Task<IReadOnlyList<VideoCandidate>> SearchAsync(string query, CancellationToken ct = default)
    {
        var normalizedQuery = NormalizeQuery(query);
        if (normalizedQuery is null)
            return [];

        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            _logger.LogWarning(
                "YouTube API key is not configured (AiStudyNotes:YouTubeApiKey or YOUTUBE_API_KEY); returning no video candidates.");
            return [];
        }

        try
        {
            var searchUrl =
                $"{SearchEndpoint}?part=snippet&type=video&maxResults={MaxSearchResults}" +
                $"&q={Uri.EscapeDataString(normalizedQuery)}&key={Uri.EscapeDataString(_apiKey)}";

            using var searchResponse = await _httpClient.GetAsync(searchUrl, ct);
            if (!searchResponse.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "YouTube search request failed with status {StatusCode}; returning no video candidates.",
                    (int)searchResponse.StatusCode);
                return [];
            }

            var searchJson = await searchResponse.Content.ReadAsStringAsync(ct);
            var hits = ParseSearchHits(searchJson);
            if (hits.Count == 0)
                return [];

            var ids = string.Join(",", hits.Select(hit => Uri.EscapeDataString(hit.VideoId)));
            var videosUrl =
                $"{VideosEndpoint}?part=contentDetails,snippet&id={ids}&key={Uri.EscapeDataString(_apiKey)}";

            using var videosResponse = await _httpClient.GetAsync(videosUrl, ct);
            if (!videosResponse.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "YouTube videos request failed with status {StatusCode}; returning no video candidates.",
                    (int)videosResponse.StatusCode);
                return [];
            }

            var videosJson = await videosResponse.Content.ReadAsStringAsync(ct);
            return ParseCandidates(videosJson, hits);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            _logger.LogWarning(
                "YouTube search failed ({ExceptionType}); returning no video candidates.",
                ex.GetType().Name);
            return [];
        }
    }

    /// <summary>
    /// Trims the query and enforces the search-query contract: at most 100
    /// characters (truncated) and never URL-shaped. Returns null for
    /// empty/URL-shaped queries, which callers treat as "no search".
    /// </summary>
    private string? NormalizeQuery(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return null;

        var trimmed = query.Trim();
        if (trimmed.Contains("://", StringComparison.Ordinal)
            || trimmed.Contains("youtube.com", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains("youtu.be", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Rejected URL-shaped YouTube search query; returning no video candidates.");
            return null;
        }

        return trimmed.Length > MaxQueryLength ? trimmed[..MaxQueryLength] : trimmed;
    }

    private sealed record SearchHit(string VideoId, string? Title, string? Channel, int RelevanceIndex);

    private sealed record RankedCandidate(VideoCandidate Candidate, int RelevanceIndex);

    private static List<SearchHit> ParseSearchHits(string searchJson)
    {
        var hits = new List<SearchHit>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        using var doc = JsonDocument.Parse(searchJson);
        if (!TryGetProperty(doc.RootElement, "items", out var items) || items.ValueKind != JsonValueKind.Array)
            return hits;

        var index = 0;
        foreach (var item in items.EnumerateArray())
        {
            var relevanceIndex = index++;
            if (!TryGetProperty(item, "id", out var id) || id.ValueKind != JsonValueKind.Object)
                continue;
            var videoId = GetOptionalString(id, "videoId")?.Trim();
            if (string.IsNullOrEmpty(videoId) || !seen.Add(videoId))
                continue;

            string? title = null;
            string? channel = null;
            if (TryGetProperty(item, "snippet", out var snippet) && snippet.ValueKind == JsonValueKind.Object)
            {
                if (IsLiveBroadcast(snippet))
                    continue;
                title = GetOptionalString(snippet, "title");
                channel = GetOptionalString(snippet, "channelTitle");
            }

            hits.Add(new SearchHit(videoId, title, channel, relevanceIndex));
        }

        return hits;
    }

    private static IReadOnlyList<VideoCandidate> ParseCandidates(string videosJson, List<SearchHit> hits)
    {
        var hitsById = new Dictionary<string, SearchHit>(StringComparer.Ordinal);
        foreach (var hit in hits)
            hitsById[hit.VideoId] = hit;

        var ranked = new List<RankedCandidate>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        using var doc = JsonDocument.Parse(videosJson);
        if (!TryGetProperty(doc.RootElement, "items", out var items) || items.ValueKind != JsonValueKind.Array)
            return ranked.Select(entry => entry.Candidate).ToList();

        foreach (var item in items.EnumerateArray())
        {
            var videoId = GetOptionalString(item, "id")?.Trim();
            if (string.IsNullOrEmpty(videoId) || !seen.Add(videoId))
                continue;
            if (!hitsById.TryGetValue(videoId, out var hit))
                continue;

            // Live/upcoming streams carry liveStreamingDetails (and a live
            // liveBroadcastContent); they are never study-note suggestions.
            if (TryGetProperty(item, "liveStreamingDetails", out var liveDetails)
                && liveDetails.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined))
                continue;

            string? title = null;
            string? channel = null;
            if (TryGetProperty(item, "snippet", out var snippet) && snippet.ValueKind == JsonValueKind.Object)
            {
                if (IsLiveBroadcast(snippet))
                    continue;
                title = GetOptionalString(snippet, "title");
                channel = GetOptionalString(snippet, "channelTitle");
            }

            string? duration = null;
            if (TryGetProperty(item, "contentDetails", out var contentDetails)
                && contentDetails.ValueKind == JsonValueKind.Object)
            {
                duration = GetOptionalString(contentDetails, "duration");
            }

            var durationSeconds = ParseDurationSeconds(duration);
            if (durationSeconds is int seconds && seconds < MinDurationSeconds)
                continue;

            var candidate = new VideoCandidate(
                Title: string.IsNullOrWhiteSpace(title) ? hit.Title ?? string.Empty : title.Trim(),
                Url: $"https://www.youtube.com/watch?v={videoId}",
                Channel: string.IsNullOrWhiteSpace(channel) ? hit.Channel ?? string.Empty : channel.Trim(),
                DurationSeconds: durationSeconds);

            ranked.Add(new RankedCandidate(candidate, hit.RelevanceIndex));
        }

        return ranked
            .OrderByDescending(entry => IsPreferredDuration(entry.Candidate.DurationSeconds) ? 1 : 0)
            .ThenBy(entry => entry.RelevanceIndex)
            .Take(MaxCandidates)
            .Select(entry => entry.Candidate)
            .ToList();
    }

    private static bool IsPreferredDuration(int? durationSeconds) =>
        durationSeconds is >= PreferredMinDurationSeconds and <= PreferredMaxDurationSeconds;

    private static bool IsLiveBroadcast(JsonElement snippet)
    {
        var content = GetOptionalString(snippet, "liveBroadcastContent");
        return string.Equals(content, "live", StringComparison.OrdinalIgnoreCase)
            || string.Equals(content, "upcoming", StringComparison.OrdinalIgnoreCase);
    }

    private static int? ParseDurationSeconds(string? duration)
    {
        if (string.IsNullOrWhiteSpace(duration))
            return null;

        try
        {
            var span = XmlConvert.ToTimeSpan(duration.Trim());
            return (int)Math.Round(span.TotalSeconds);
        }
        catch (Exception ex) when (ex is FormatException or XmlException or OverflowException)
        {
            return null;
        }
    }

    private static bool TryGetProperty(JsonElement obj, string name, out JsonElement value)
    {
        value = default;
        if (obj.ValueKind != JsonValueKind.Object)
            return false;

        foreach (var property in obj.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        return false;
    }

    private static string? GetOptionalString(JsonElement root, string name)
    {
        if (!TryGetProperty(root, name, out var element) || element.ValueKind != JsonValueKind.String)
            return null;

        return element.GetString();
    }
}
