namespace JamQuest.Infrastructure.Options;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public bool AutoMigrateOnStartup { get; set; } = true;
}
