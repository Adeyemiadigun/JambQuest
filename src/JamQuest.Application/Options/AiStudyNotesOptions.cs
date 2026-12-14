namespace JamQuest.Application.Options;

/// <summary>
/// Configuration for AI study-note generation (Gemini generator + verifier).
/// Bound from the <c>AiStudyNotes</c> section; API keys themselves come from
/// configuration or the <c>GEMINI_API_KEY</c> / <c>YOUTUBE_API_KEY</c> environment
/// variables, never from source.
/// Feature is disabled by default so manual notes keep working until enabled.
/// </summary>
public sealed class AiStudyNotesOptions
{
    public const string SectionName = "AiStudyNotes";

    public bool Enabled { get; set; } = false;
    public string? GeminiApiKey { get; set; }
    public string? YouTubeApiKey { get; set; }
    public string GeneratorModel { get; set; } = string.Empty;
    public string VerifierModel { get; set; } = string.Empty;
    public int PassThreshold { get; set; } = 75;
    public int BorderlineThreshold { get; set; } = 60;
    public int PersonalDeliveryThreshold { get; set; } = 60;
    public int PersonalCooldownHours { get; set; } = 24;
    public int MaxPersonalGenerationsPerDayPerStudent { get; set; } = 5;
    public int MaxGenerationsPerDay { get; set; } = 200;
    public int MaxYouTubeSearchesPerDay { get; set; } = 100;
    public int SampleQuestionCount { get; set; } = 20;

    public bool IsConfigured =>
        Enabled
        && (!string.IsNullOrWhiteSpace(GeminiApiKey)
            || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GEMINI_API_KEY")))
        && !string.IsNullOrWhiteSpace(GeneratorModel)
        && !string.IsNullOrWhiteSpace(VerifierModel);
}
