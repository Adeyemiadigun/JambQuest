using JamQuest.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace JamQuest.Infrastructure.Options;

public sealed class PracticeSettings : IPracticeSettings
{
    public PracticeSettings(IConfiguration configuration)
    {
        var value = configuration.GetValue<int?>("Practice:DefaultQuestionCount") ?? 20;
        if (value is < 1 or > 200)
            throw new InvalidOperationException("Practice:DefaultQuestionCount must be between 1 and 200.");

        DefaultQuestionCount = value;
    }

    public int DefaultQuestionCount { get; }
}
