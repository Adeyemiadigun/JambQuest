using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using JamQuest.Application.Interfaces;
using JamQuest.Application.Options;
using JamQuest.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JamQuest.Tests;

public class StudyNoteAiServicesTests
{
    private const string GeneratorModel = "test-generator-model";
    private const string VerifierModel = "test-verifier-model";
    private const string ApiKey = "test-gemini-key";

    [Fact]
    public async Task GenerateAsync_SharedContext_SendsToGeneratorModelAndParsesNote()
    {
        var handler = new RecordingHandler(BuildGeminiResponse(ValidNoteInnerJson()));
        var service = CreateService(handler);

        var note = await service.GenerateAsync(SharedContext(), revisionCriticisms: null);

        note.Title.Should().Be("Motion Basics");
        note.Content.Should().Contain("velocity");
        note.KeyConcepts.Should().Contain("acceleration");
        note.KeyFormulas.Should().Be("v = u + at");
        note.WorkedExample.Should().Contain("car");
        note.VideoSearchQuery.Should().Be("Physics Motion JAMB past questions explained");
        note.PromptVersion.Should().Be("study-note-v2");

        handler.RequestUri.Should().Be(
            $"https://generativelanguage.googleapis.com/v1beta/models/{GeneratorModel}:generateContent");
        handler.ApiKeyHeader.Should().Be(ApiKey);
        handler.RequestBody.Should().Contain("Physics");
        handler.RequestBody.Should().Contain("Motion");
        handler.RequestBody.Should().Contain("A car accelerates uniformly from rest");
        handler.RequestBody.Should().Contain("20 m/s");
        // v2 completeness markers: substantial dossier target, concept count,
        // two worked examples, and the coverage areas named in the brief.
        handler.RequestBody.Should().Contain("2,500-4,500");
        handler.RequestBody.Should().Contain("6-10");
        handler.RequestBody.Should().Contain("Example 2");
        handler.RequestBody.Should().Contain("SI units");
        handler.RequestBody.Should().Contain("JAMB traps");
    }

    [Fact]
    public async Task GenerateAsync_PersonalContext_IncludesErrorCategoryAndPersonalPromptVersion()
    {
        var handler = new RecordingHandler(BuildGeminiResponse(ValidNoteInnerJson()));
        var service = CreateService(handler);
        var ctx = SharedContext() with
        {
            Personal = new PersonalStudyContext(
                BestScorePercentage: 55.0,
                AttemptsInTopic: 9,
                TopErrorCategories: ["sign_errors"],
                RecentMissedStems: ["A ball is thrown vertically upwards"],
                FocusText: "focus on unit conversions and graph slopes")
        };

        var note = await service.GenerateAsync(ctx, revisionCriticisms: null);

        note.PromptVersion.Should().Be("study-note-personal-v2");
        handler.RequestBody.Should().Contain("sign_errors");
        // Assert on the decoded user prompt: the default JSON encoder escapes
        // '<'/'>' in the raw request body, so the markers are only literal
        // once the payload is parsed.
        var userPrompt = GetUserPromptText(handler.RequestBody!);
        userPrompt.Should().Contain("<<<STUDENT_FOCUS>>>");
        userPrompt.Should().Contain("<<<END_STUDENT_FOCUS>>>");
        userPrompt.Should().Contain("focus on unit conversions and graph slopes");
        userPrompt.Should().Contain("Address this focus explicitly");
        // PersonalStudyContext carries no identifiers, so no email/account data can reach the provider.
        handler.RequestBody.Should().NotContain("@");
    }

    [Fact]
    public async Task GenerateAsync_PersonalWithoutFocus_OmitsStudentFocusBlock()
    {
        var handler = new RecordingHandler(BuildGeminiResponse(ValidNoteInnerJson()));
        var service = CreateService(handler);
        var ctx = SharedContext() with
        {
            Personal = new PersonalStudyContext(
                BestScorePercentage: 55.0,
                AttemptsInTopic: 9,
                TopErrorCategories: ["sign_errors"],
                RecentMissedStems: ["A ball is thrown vertically upwards"],
                FocusText: null)
        };

        var note = await service.GenerateAsync(ctx, revisionCriticisms: null);

        note.PromptVersion.Should().Be("study-note-personal-v2");
        var userPrompt = GetUserPromptText(handler.RequestBody!);
        userPrompt.Should().NotContain("<<<STUDENT_FOCUS>>>");
        userPrompt.Should().NotContain("<<<END_STUDENT_FOCUS>>>");
    }

    [Fact]
    public async Task GenerateAsync_MalformedJsonResponse_ThrowsInvalidJson()
    {
        var handler = new RecordingHandler(BuildGeminiResponse("this is not json {{{"));
        var service = CreateService(handler);

        var act = () => service.GenerateAsync(SharedContext(), revisionCriticisms: null);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*invalid JSON*");
    }

    [Fact]
    public async Task GenerateAsync_ArrayValuedKeyConcepts_ParsesAsNewlineJoinedString()
    {
        var inner = JsonSerializer.Serialize(new
        {
            title = "Motion Basics",
            content = "Motion is described by velocity and acceleration.",
            keyConcepts = new[] { "- velocity", "- acceleration" },
            keyFormulas = "v = u + at",
            workedExample = "A car accelerates from rest...",
            videoSearchQuery = "Physics Motion JAMB past questions explained"
        });
        var handler = new RecordingHandler(BuildGeminiResponse(inner));
        var service = CreateService(handler);

        var note = await service.GenerateAsync(SharedContext(), revisionCriticisms: null);

        note.KeyConcepts.Should().Be("- velocity\n- acceleration");
        handler.RequestBody.Should().Contain("MUST each be a single JSON string");
        handler.RequestBody.Should().Contain("never a JSON array or object");
    }

    [Fact]
    public async Task GenerateAsync_ArrayValuedWorkedExample_ParsesAsNewlineJoinedString()
    {
        var inner = JsonSerializer.Serialize(new
        {
            title = "Motion Basics",
            content = "Motion is described by velocity and acceleration.",
            keyConcepts = "- velocity\n- acceleration",
            keyFormulas = "v = u + at",
            workedExample = new[] { "Example 1: a = 5 m/s2, t = 4s, v = 20 m/s.", "Example 2: check the steps and answer." },
            videoSearchQuery = "Physics Motion JAMB past questions explained"
        });
        var handler = new RecordingHandler(BuildGeminiResponse(inner));
        var service = CreateService(handler);

        var note = await service.GenerateAsync(SharedContext(), revisionCriticisms: null);

        note.WorkedExample.Should().Be("Example 1: a = 5 m/s2, t = 4s, v = 20 m/s.\nExample 2: check the steps and answer.");
    }

    [Fact]
    public async Task GenerateAsync_MixedContentStringAndArrayKeyConcepts_Parses()
    {
        var inner = JsonSerializer.Serialize(new
        {
            title = "Motion Basics",
            content = "Motion is described by velocity and acceleration.",
            keyConcepts = new[] { "- displacement", "- speed", "- velocity" },
            keyFormulas = "v = u + at",
            workedExample = "A car accelerates from rest...",
            videoSearchQuery = "Physics Motion JAMB past questions explained"
        });
        var handler = new RecordingHandler(BuildGeminiResponse(inner));
        var service = CreateService(handler);

        var note = await service.GenerateAsync(SharedContext(), revisionCriticisms: null);

        note.Title.Should().Be("Motion Basics");
        note.Content.Should().Be("Motion is described by velocity and acceleration.");
        note.KeyConcepts.Should().Be("- displacement\n- speed\n- velocity");
    }

    [Fact]
    public async Task GenerateAsync_ArrayWithNonStringElement_ThrowsInvalidJson()
    {
        var inner = JsonSerializer.Serialize(new
        {
            title = "Motion Basics",
            content = "Motion is described by velocity and acceleration.",
            keyConcepts = new object[] { "- velocity", 42 },
            keyFormulas = "v = u + at",
            workedExample = "A car accelerates from rest...",
            videoSearchQuery = "Physics Motion JAMB past questions explained"
        });
        var handler = new RecordingHandler(BuildGeminiResponse(inner));
        var service = CreateService(handler);

        var act = () => service.GenerateAsync(SharedContext(), revisionCriticisms: null);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*invalid JSON*");
    }

    [Fact]
    public async Task GenerateAsync_OverlongContent_ThrowsExceeds()
    {
        var inner = JsonSerializer.Serialize(new
        {
            title = "Motion Basics",
            content = new string('a', 10_001),
            keyConcepts = "kc",
            keyFormulas = "kf",
            workedExample = "we",
            videoSearchQuery = "Physics Motion JAMB past questions explained"
        });
        var handler = new RecordingHandler(BuildGeminiResponse(inner));
        var service = CreateService(handler);

        var act = () => service.GenerateAsync(SharedContext(), revisionCriticisms: null);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*exceeds*");
    }

    [Fact]
    public async Task GradeAsync_UsesVerifierModelAndParsesGrade()
    {
        const string candidateUrl = "https://www.youtube.com/watch?v=abc123";
        var inner = JsonSerializer.Serialize(new
        {
            score = 82,
            breakdown = new Dictionary<string, int>
            {
                ["factual_accuracy"] = 30,
                ["clarity"] = 12
            },
            criticisms = new[] { "Worked example jumps a step" },
            videoRelevance = new Dictionary<string, int> { [candidateUrl] = 88 }
        });
        var handler = new RecordingHandler(BuildGeminiResponse(inner));
        var service = CreateService(handler);
        var draft = new GeneratedStudyNote(
            "Motion Basics", "Some content", "kc", "kf", "we",
            "Physics Motion JAMB past questions explained", "study-note-v2");
        var videos = new[] { new VideoCandidate("Motion lecture", candidateUrl, "Physics Channel", 750) };

        var grade = await service.GradeAsync(SharedContext(), draft, videos);

        grade.Score.Should().Be(82);
        grade.Breakdown.Should().ContainKey("factual_accuracy").WhoseValue.Should().Be(30);
        grade.Criticisms.Should().ContainSingle().Which.Should().Be("Worked example jumps a step");
        grade.VideoRelevanceByUrl.Should().ContainKey(candidateUrl).WhoseValue.Should().Be(88);

        handler.RequestUri.Should().Be(
            $"https://generativelanguage.googleapis.com/v1beta/models/{VerifierModel}:generateContent");
        handler.RequestBody.Should().Contain("Motion Basics");
        handler.RequestBody.Should().Contain(candidateUrl);

        using var requestDoc = JsonDocument.Parse(handler.RequestBody);
        var temperature = requestDoc.RootElement
            .GetProperty("generationConfig").GetProperty("temperature").GetDouble();
        temperature.Should().Be(0.2);

        // v2 verifier strictness: independent recompute plus hard caps.
        handler.RequestBody.Should().Contain("recompute");
        handler.RequestBody.Should().Contain("caps");
        handler.RequestBody.Should().Contain("15/35");
        handler.RequestBody.Should().Contain("8/20");
    }

    [Fact]
    public void AiStudyNotesOptions_DefaultSampleQuestionCount_Is20()
    {
        new AiStudyNotesOptions().SampleQuestionCount.Should().Be(20);
    }

    [Fact]
    public async Task GradeAsync_PathologicalVerifierOutput_ClampsValuesAndCapsEntriesAndCriticisms()
    {
        var breakdown = new Dictionary<string, int> { ["too_low"] = -25, ["too_high"] = 150 };
        for (var i = 0; i < 30; i++)
            breakdown[$"dimension_{i}"] = 50;
        var relevance = new Dictionary<string, int>
        {
            ["https://www.youtube.com/watch?v=low"] = -1,
            ["https://www.youtube.com/watch?v=high"] = 101
        };
        for (var i = 0; i < 30; i++)
            relevance[$"https://www.youtube.com/watch?v=extra{i}"] = 10;
        var criticisms = new List<string> { new string('x', 500) };
        for (var i = 0; i < 30; i++)
            criticisms.Add($"criticism {i}");
        var inner = JsonSerializer.Serialize(new
        {
            score = 82,
            breakdown,
            criticisms,
            videoRelevance = relevance
        });
        var handler = new RecordingHandler(BuildGeminiResponse(inner));
        var service = CreateService(handler);
        var draft = new GeneratedStudyNote(
            "Motion Basics", "Some content", "kc", "kf", "we",
            "Physics Motion JAMB past questions explained", "study-note-v2");

        var grade = await service.GradeAsync(SharedContext(), draft, []);

        grade.Breakdown.Should().HaveCount(20);
        grade.Breakdown["too_low"].Should().Be(0);
        grade.Breakdown["too_high"].Should().Be(100);
        grade.Breakdown.Values.Should().OnlyContain(v => v >= 0 && v <= 100);
        grade.VideoRelevanceByUrl.Should().HaveCount(20);
        grade.VideoRelevanceByUrl["https://www.youtube.com/watch?v=low"].Should().Be(0);
        grade.VideoRelevanceByUrl["https://www.youtube.com/watch?v=high"].Should().Be(100);
        grade.Criticisms.Should().HaveCount(20);
        grade.Criticisms[0].Should().HaveLength(200);
    }

    [Fact]
    public async Task GenerateAsync_MissingApiKey_ThrowsNotConfigured()
    {
        var originalKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);
        try
        {
            var handler = new RecordingHandler(BuildGeminiResponse(ValidNoteInnerJson()));
            var service = CreateService(handler, new AiStudyNotesOptions
            {
                Enabled = true,
                GeminiApiKey = null,
                GeneratorModel = GeneratorModel,
                VerifierModel = VerifierModel
            });

            var act = () => service.GenerateAsync(SharedContext(), revisionCriticisms: null);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*not configured*");
            handler.CallCount.Should().Be(0);
        }
        finally
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", originalKey);
        }
    }

    [Fact]
    public async Task SearchAsync_ValidResponses_ReturnsCandidateWithParsedDurationAndChannel()
    {
        var handler = new YouTubeFakeHandler(
            BuildYouTubeSearchJson(("abc123_-XYZ", "Motion lecture", "Search Channel")),
            BuildYouTubeVideosJson(("abc123_-XYZ", "Motion lecture", "Physics Channel", "PT12M30S", false)));
        var service = CreateYouTubeService(handler);

        var results = await service.SearchAsync("Physics Motion JAMB past questions explained");

        results.Should().ContainSingle();
        var candidate = results[0];
        candidate.Title.Should().Be("Motion lecture");
        candidate.Url.Should().Be("https://www.youtube.com/watch?v=abc123_-XYZ");
        candidate.Channel.Should().Be("Physics Channel");
        candidate.DurationSeconds.Should().Be(750);

        handler.CallCount.Should().Be(2);
        var searchUri = handler.RequestUris[0];
        searchUri.AbsolutePath.Should().EndWith("/youtube/v3/search");
        GetQueryParameter(searchUri, "part").Should().Be("snippet");
        GetQueryParameter(searchUri, "type").Should().Be("video");
        GetQueryParameter(searchUri, "maxResults").Should().Be("8");
        GetQueryParameter(searchUri, "q").Should().Be("Physics Motion JAMB past questions explained");
        GetQueryParameter(searchUri, "key").Should().Be("test-youtube-key");

        var videosUri = handler.RequestUris[1];
        videosUri.AbsolutePath.Should().EndWith("/youtube/v3/videos");
        GetQueryParameter(videosUri, "part").Should().Be("contentDetails,snippet");
        GetQueryParameter(videosUri, "id").Should().Be("abc123_-XYZ");
        GetQueryParameter(videosUri, "key").Should().Be("test-youtube-key");
    }

    [Fact]
    public async Task SearchAsync_FiltersLiveAndShorts_OrdersInRangeFirstThenRelevance_AndCapsAtThree()
    {
        var handler = new YouTubeFakeHandler(
            BuildYouTubeSearchJson(
                ("v_long", "Very long lecture", "Channel A"),
                ("v_short", "Short clip", "Channel B"),
                ("v_live", "Live stream", "Channel C"),
                ("v_good1", "Good lecture one", "Channel D"),
                ("v_good2", "Good lecture two", "Channel E"),
                ("v_good3", "Good lecture three", "Channel F"),
                ("v_good4", "Good lecture four", "Channel G")),
            BuildYouTubeVideosJson(
                ("v_long", "Very long lecture", "Channel A", "PT40M", false),
                ("v_short", "Short clip", "Channel B", "PT0M45S", false),
                ("v_live", "Live stream", "Channel C", "PT12M", true),
                ("v_good1", "Good lecture one", "Channel D", "PT12M30S", false),
                ("v_good2", "Good lecture two", "Channel E", "PT5M", false),
                ("v_good3", "Good lecture three", "Channel F", "PT10M", false),
                ("v_good4", "Good lecture four", "Channel G", "PT8M", false)));
        var service = CreateYouTubeService(handler);

        var results = await service.SearchAsync("Physics Motion JAMB explained");

        // Short (45s) and live are dropped; in-range (180-1800s) videos come first
        // in search-relevance order, ahead of the 40-minute video; capped at 3.
        results.Select(r => r.Url).Should().Equal(
            "https://www.youtube.com/watch?v=v_good1",
            "https://www.youtube.com/watch?v=v_good2",
            "https://www.youtube.com/watch?v=v_good3");
        results.Select(r => r.DurationSeconds).Should().Equal(750, 300, 600);
    }

    [Fact]
    public async Task SearchAsync_NoApiKey_ReturnsEmptyAndMakesNoHttpCalls()
    {
        var originalKey = Environment.GetEnvironmentVariable("YOUTUBE_API_KEY");
        Environment.SetEnvironmentVariable("YOUTUBE_API_KEY", null);
        try
        {
            var handler = new YouTubeFakeHandler(
                BuildYouTubeSearchJson(("abc123", "Motion lecture", "Physics Channel")),
                BuildYouTubeVideosJson(("abc123", "Motion lecture", "Physics Channel", "PT12M30S", false)));
            var service = CreateYouTubeService(handler, new AiStudyNotesOptions
            {
                Enabled = true,
                GeminiApiKey = ApiKey,
                YouTubeApiKey = null,
                GeneratorModel = GeneratorModel,
                VerifierModel = VerifierModel
            });

            var results = await service.SearchAsync("Physics Motion JAMB explained");

            results.Should().BeEmpty();
            handler.CallCount.Should().Be(0);
        }
        finally
        {
            Environment.SetEnvironmentVariable("YOUTUBE_API_KEY", originalKey);
        }
    }

    [Fact]
    public async Task SearchAsync_UsesEnvironmentApiKeyWhenOptionMissing()
    {
        var originalKey = Environment.GetEnvironmentVariable("YOUTUBE_API_KEY");
        Environment.SetEnvironmentVariable("YOUTUBE_API_KEY", "test-youtube-env-key");
        try
        {
            var handler = new YouTubeFakeHandler(
                BuildYouTubeSearchJson(("abc123", "Motion lecture", "Physics Channel")),
                BuildYouTubeVideosJson(("abc123", "Motion lecture", "Physics Channel", "PT12M30S", false)));
            var service = CreateYouTubeService(handler, new AiStudyNotesOptions
            {
                Enabled = true,
                GeminiApiKey = ApiKey,
                YouTubeApiKey = null,
                GeneratorModel = GeneratorModel,
                VerifierModel = VerifierModel
            });

            var results = await service.SearchAsync("Physics Motion JAMB explained");

            results.Should().ContainSingle();
            GetQueryParameter(handler.RequestUris[0], "key").Should().Be("test-youtube-env-key");
        }
        finally
        {
            Environment.SetEnvironmentVariable("YOUTUBE_API_KEY", originalKey);
        }
    }

    [Fact]
    public async Task SearchAsync_Http403_ReturnsEmptyAndDoesNotThrow()
    {
        var handler = new YouTubeFakeHandler(
            searchBody: "{}",
            videosBody: "{}",
            searchStatus: HttpStatusCode.Forbidden);
        var service = CreateYouTubeService(handler);

        var act = () => service.SearchAsync("Physics Motion JAMB explained");

        var resultsAwaited = await act.Should().NotThrowAsync();
        resultsAwaited.Subject.Should().BeEmpty();
        handler.CallCount.Should().Be(1);
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=abc123")]
    [InlineData("www.youtube.com/watch?v=abc123")]
    [InlineData("https://youtu.be/abc123")]
    public async Task SearchAsync_UrlShapedQuery_ReturnsEmptyAndMakesNoHttpCalls(string query)
    {
        var handler = new YouTubeFakeHandler(
            BuildYouTubeSearchJson(("abc123", "Motion lecture", "Physics Channel")),
            BuildYouTubeVideosJson(("abc123", "Motion lecture", "Physics Channel", "PT12M30S", false)));
        var service = CreateYouTubeService(handler);

        var results = await service.SearchAsync(query);

        results.Should().BeEmpty();
        handler.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task SearchAsync_QueryLongerThan100Chars_TruncatesQueryTo100Chars()
    {
        var longQuery = string.Concat(Enumerable.Repeat("Physics Motion ", 12)).Trim(); // 179 chars
        longQuery.Length.Should().BeGreaterThan(100);
        var handler = new YouTubeFakeHandler(
            BuildYouTubeSearchJson(("abc123", "Motion lecture", "Physics Channel")),
            BuildYouTubeVideosJson(("abc123", "Motion lecture", "Physics Channel", "PT12M30S", false)));
        var service = CreateYouTubeService(handler);

        var results = await service.SearchAsync(longQuery);

        results.Should().ContainSingle();
        var sentQuery = GetQueryParameter(handler.RequestUris[0], "q");
        sentQuery.Should().HaveLength(100);
        sentQuery.Should().Be(longQuery[..100]);
    }

    [Fact]
    public async Task SearchAsync_WhitespaceQuery_ReturnsEmptyAndMakesNoHttpCalls()
    {
        var handler = new YouTubeFakeHandler(
            BuildYouTubeSearchJson(("abc123", "Motion lecture", "Physics Channel")),
            BuildYouTubeVideosJson(("abc123", "Motion lecture", "Physics Channel", "PT12M30S", false)));
        var service = CreateYouTubeService(handler);

        var results = await service.SearchAsync("   ");

        results.Should().BeEmpty();
        handler.CallCount.Should().Be(0);
    }

    private static YouTubeSearchService CreateYouTubeService(YouTubeFakeHandler handler, AiStudyNotesOptions? options = null) =>
        new(
            new HttpClient(handler),
            Options.Create(options ?? new AiStudyNotesOptions
            {
                Enabled = true,
                GeminiApiKey = ApiKey,
                YouTubeApiKey = "test-youtube-key",
                GeneratorModel = GeneratorModel,
                VerifierModel = VerifierModel
            }),
            NullLogger<YouTubeSearchService>.Instance);

    private static string GetUserPromptText(string requestBody)
    {
        using var doc = JsonDocument.Parse(requestBody);
        return doc.RootElement
            .GetProperty("contents")[0]
            .GetProperty("parts")[0]
            .GetProperty("text").GetString()!;
    }

    private static string? GetQueryParameter(Uri uri, string name)
    {
        var query = uri.Query.TrimStart('?');
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (string.Equals(Uri.UnescapeDataString(parts[0]), name, StringComparison.Ordinal))
                return parts.Length == 2 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
        }

        return null;
    }

    private static string BuildYouTubeSearchJson(params (string Id, string Title, string Channel)[] items) =>
        JsonSerializer.Serialize(new
        {
            items = items.Select(item => new Dictionary<string, object?>
            {
                ["id"] = new Dictionary<string, object?> { ["videoId"] = item.Id },
                ["snippet"] = new Dictionary<string, object?>
                {
                    ["title"] = item.Title,
                    ["channelTitle"] = item.Channel,
                    ["liveBroadcastContent"] = "none"
                }
            }).ToArray()
        });

    private static string BuildYouTubeVideosJson(
        params (string Id, string Title, string Channel, string Duration, bool Live)[] items) =>
        JsonSerializer.Serialize(new
        {
            items = items.Select(item =>
            {
                var entry = new Dictionary<string, object?>
                {
                    ["id"] = item.Id,
                    ["snippet"] = new Dictionary<string, object?>
                    {
                        ["title"] = item.Title,
                        ["channelTitle"] = item.Channel,
                        ["liveBroadcastContent"] = item.Live ? "live" : "none"
                    },
                    ["contentDetails"] = new Dictionary<string, object?> { ["duration"] = item.Duration }
                };
                if (item.Live)
                {
                    entry["liveStreamingDetails"] = new Dictionary<string, object?>
                    {
                        ["actualStartTime"] = "2026-12-12T10:00:00Z"
                    };
                }

                return entry;
            }).ToArray()
        });

    private static GeminiStudyNoteAiService CreateService(RecordingHandler handler, AiStudyNotesOptions? options = null) =>
        new(
            new HttpClient(handler),
            Options.Create(options ?? new AiStudyNotesOptions
            {
                Enabled = true,
                GeminiApiKey = ApiKey,
                GeneratorModel = GeneratorModel,
                VerifierModel = VerifierModel
            }),
            NullLogger<GeminiStudyNoteAiService>.Instance);

    private static StudyNoteGenerationContext SharedContext() => new(
        TopicId: 42,
        SubjectId: 7,
        SubjectName: "Physics",
        TopicName: "Motion",
        PrerequisiteNames: [],
        SampleQuestions:
        [
            new SampleQuestion(
                "A car accelerates uniformly from rest. What is its velocity after 4s?",
                "20 m/s",
                "v = u + at = 0 + 5 x 4 = 20 m/s",
                null)
        ],
        Personal: null);

    private static string ValidNoteInnerJson() => JsonSerializer.Serialize(new
    {
        title = "Motion Basics",
        content = "Motion is described by velocity and acceleration.",
        keyConcepts = "- velocity\n- acceleration",
        keyFormulas = "v = u + at",
        workedExample = "A car accelerates from rest...",
        videoSearchQuery = "Physics Motion JAMB past questions explained"
    });

    private static string BuildGeminiResponse(string innerJson) => JsonSerializer.Serialize(new
    {
        candidates = new[]
        {
            new
            {
                content = new
                {
                    parts = new[] { new { text = innerJson } }
                }
            }
        }
    });

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly string _responseBody;

        public RecordingHandler(string responseBody) => _responseBody = responseBody;

        public Uri? RequestUri { get; private set; }
        public string? RequestBody { get; private set; }
        public string? ApiKeyHeader { get; private set; }
        public int CallCount { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            RequestUri = request.RequestUri;
            RequestBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            ApiKeyHeader = request.Headers.TryGetValues("x-goog-api-key", out var values)
                ? values.FirstOrDefault()
                : null;

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_responseBody, Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class YouTubeFakeHandler : HttpMessageHandler
    {
        private readonly string _searchBody;
        private readonly string _videosBody;
        private readonly HttpStatusCode _searchStatus;
        private readonly HttpStatusCode _videosStatus;

        public YouTubeFakeHandler(
            string searchBody,
            string videosBody,
            HttpStatusCode searchStatus = HttpStatusCode.OK,
            HttpStatusCode videosStatus = HttpStatusCode.OK)
        {
            _searchBody = searchBody;
            _videosBody = videosBody;
            _searchStatus = searchStatus;
            _videosStatus = videosStatus;
        }

        public List<Uri> RequestUris { get; } = [];
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            RequestUris.Add(request.RequestUri!);

            var isSearch = request.RequestUri!.AbsolutePath.EndsWith("/search", StringComparison.OrdinalIgnoreCase);
            return Task.FromResult(new HttpResponseMessage(isSearch ? _searchStatus : _videosStatus)
            {
                Content = new StringContent(isSearch ? _searchBody : _videosBody, Encoding.UTF8, "application/json")
            });
        }
    }
}
