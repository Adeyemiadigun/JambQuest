namespace JamQuest.Infrastructure.Options;

public sealed class NvidiaOptions
{
    public const string SectionName = "Nvidia";

    public string? ApiKey { get; set; }
    public string EmbeddingModel { get; set; } = "nvidia/llama-3.2-nv-embedqa-1b-v2";
    public string BaseUrl { get; set; } = "https://integrate.api.nvidia.com/v1";
}
