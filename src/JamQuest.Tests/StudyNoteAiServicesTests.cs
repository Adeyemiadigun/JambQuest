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
        note.PromptVersion.Should().Be("study-note-v1");

        handler.RequestUri.Should().Be(
            $"https://generativelanguage.googleapis.com/v1beta/models/{GeneratorModel}:generateContent");
        handler.ApiKeyHeader.Should().Be(ApiKey);
        handler.RequestBody.Should().Contain("Physics");
        handler.RequestBody.Should().Contain("Motion");
        handler.RequestBody.Should().Contain("A car accelerates uniformly from rest");
        handler.RequestBody.Should().Contain("20 m/s");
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
                RecentMissedStems: ["A ball is thrown vertically upwards"])
        };

        var note = await service.GenerateAsync(ctx, revisionCriticisms: null);

        note.PromptVersion.Should().Be("study-note-personal-v1");
        handler.RequestBody.Should().Contain("sign_errors");
        // PersonalStudyContext carries no identifiers, so no email/account data can reach the provider.
        handler.RequestBody.Should().NotContain("@");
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
            "Physics Motion JAMB past questions explained", "study-note-v1");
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
}
