namespace JamQuest.Infrastructure.Options;

public sealed class NvidiaOptions
{
    public const string SectionName = "Nvidia";

    public string? ApiKey { get; set; }
    public string EmbeddingModel { get; set; } = "nvidia/nv-embedqa-e5-v5";
    public string BaseUrl { get; set; } = "https://integrate.api.nvidia.com/v1";
}
