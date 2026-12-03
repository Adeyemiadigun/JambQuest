namespace JamQuest.Infrastructure.Options;

public sealed class NvidiaOptions
{
    public const string SectionName = "Nvidia";

    public string? ApiKey { get; set; }
    public string EmbeddingModel { get; set; } = "nvidia/nemotron-3.5-embed-1b";
    public string BaseUrl { get; set; } = "https://integrate.api.nvidia.com/v1";
}
