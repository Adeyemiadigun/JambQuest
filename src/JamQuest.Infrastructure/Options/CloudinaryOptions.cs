namespace JamQuest.Infrastructure.Options;

public sealed class CloudinaryOptions
{
    public const string SectionName = "Cloudinary";

    public string? CloudName { get; set; }
    public string? ApiKey { get; set; }
    public string? ApiSecret { get; set; }

    /// <summary>Folder (public ID prefix) that receives question images.</summary>
    public string Folder { get; set; } = "jamquest/questions";
}
