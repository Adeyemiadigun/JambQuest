using FluentAssertions;
using JamQuest.Application.Interfaces;
using JamQuest.Application.Options;
using JamQuest.Infrastructure;
using JamQuest.Infrastructure.Options;
using JamQuest.Infrastructure.Repositories;
using JamQuest.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace JamQuest.Tests;

public class InfrastructureRegistrationTests
{
    [Fact]
    public void AddInfrastructure_RegistersDatabaseInitializerAndAdminSeeder()
    {
        using var provider = BuildServices().BuildServiceProvider();
        using var scope = provider.CreateScope();

        scope.ServiceProvider
            .GetRequiredService<IDatabaseInitializer>()
            .Should()
            .BeOfType<DatabaseInitializer>();
        scope.ServiceProvider
            .GetRequiredService<IAdminSeeder>()
            .Should()
            .BeOfType<AdminSeeder>();
        scope.ServiceProvider
            .GetRequiredService<IImageStorageService>()
            .Should()
            .BeOfType<CloudinaryImageStorageService>();
    }

    [Fact]
    public void AddInfrastructure_RegistersStudyNoteGenerationRepositoriesAndConcreteOptions()
    {
        using var provider = BuildServices().BuildServiceProvider();
        using var scope = provider.CreateScope();

        scope.ServiceProvider
            .GetRequiredService<IStudentStudyNoteRepository>()
            .Should()
            .BeOfType<StudentStudyNoteRepository>();
        scope.ServiceProvider
            .GetRequiredService<IStudyNoteGenerationJobRepository>()
            .Should()
            .BeOfType<StudyNoteGenerationJobRepository>();
        // The pipeline handler injects AiStudyNotesOptions directly, not IOptions<T>.
        scope.ServiceProvider
            .GetRequiredService<AiStudyNotesOptions>()
            .Should()
            .NotBeNull();
    }

    [Fact]
    public void AddInfrastructure_WhenSeedAdminConfigIsPartial_ThrowsOptionsValidationException()
    {
        var overrides = new Dictionary<string, string?>
        {
            ["SeedAdmin:Email"] = "admin@example.com"
        };
        using var provider = BuildServices(overrides).BuildServiceProvider();

        var act = () => provider.GetRequiredService<IOptions<SeedAdminOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    private static IServiceCollection BuildServices(Dictionary<string, string?>? overrides = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] =
                "Host=localhost;Port=5432;Database=jamquest;Username=jamquest;Password=jamquest"
        };

        if (overrides is not null)
        {
            foreach (var pair in overrides)
                settings[pair.Key] = pair.Value;
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        return new ServiceCollection()
            .AddLogging()
            .AddInfrastructure(configuration);
    }
}
