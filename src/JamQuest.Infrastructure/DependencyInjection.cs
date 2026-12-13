using JamQuest.Application.Features.Auth.Interfaces;
using JamQuest.Application.Interfaces;
using JamQuest.Application.Options;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using JamQuest.Infrastructure.Options;
using JamQuest.Infrastructure.Repositories;
using JamQuest.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace JamQuest.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            connectionString = configuration.GetConnectionString("Default");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Database connection string is not configured. Set ConnectionStrings:DefaultConnection (or ConnectionStrings:Default).");
        }

        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName));

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<NvidiaOptions>()
            .Bind(configuration.GetSection(NvidiaOptions.SectionName));

        services.AddOptions<AiStudyNotesOptions>()
            .Bind(configuration.GetSection(AiStudyNotesOptions.SectionName));
        // The pipeline handler injects the concrete options instance directly.
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<AiStudyNotesOptions>>().Value);

        services.AddOptions<CloudinaryOptions>()
            .Bind(configuration.GetSection(CloudinaryOptions.SectionName));

        services.AddOptions<SeedAdminOptions>()
            .Bind(configuration.GetSection(SeedAdminOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<SeedAdminOptions>, SeedAdminOptionsValidator>();

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null);
            }));

        services.AddSingleton<IPracticeSettings>(sp =>
            new PracticeSettings(sp.GetRequiredService<IConfiguration>()));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ISubjectRepository, SubjectRepository>();
        services.AddScoped<IQuestionRepository, QuestionRepository>();
        services.AddScoped<IAttemptRepository, AttemptRepository>();
        services.AddScoped<ITopicMasteryRepository, TopicMasteryRepository>();
        services.AddScoped<IUserStreakRepository, UserStreakRepository>();
        services.AddScoped<IStudyNoteRepository, StudyNoteRepository>();
        services.AddScoped<IStudentStudyNoteRepository, StudentStudyNoteRepository>();
        services.AddScoped<IStudyNoteGenerationJobRepository, StudyNoteGenerationJobRepository>();
        services.AddScoped<IQuestionReportRepository, QuestionReportRepository>();
        services.AddScoped<ITopicTrendRepository, TopicTrendRepository>();
        services.AddScoped<IQuestionModelRepository, QuestionModelRepository>();
        services.AddScoped<IStudentTopicInsightRepository, StudentTopicInsightRepository>();
        services.AddScoped<IMistakeBankRepository, MistakeBankRepository>();
        services.AddScoped<IUtmeMockRepository, UtmeMockRepository>();
        services.AddScoped<ITopicPrerequisiteRepository, TopicPrerequisiteRepository>();
        services.AddScoped<IAttemptErrorTagRepository, AttemptErrorTagRepository>();
        services.AddScoped<IAdminStudentRepository, AdminStudentRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAdminSeeder, AdminSeeder>();
        services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();

        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IAuthService, JwtService>();
        services.AddSingleton<QuestionModelJobQueue>();
        services.AddSingleton<IQuestionModelJobQueue>(sp => sp.GetRequiredService<QuestionModelJobQueue>());
        services.AddHostedService<QuestionModelJobWorker>();
        services.AddSingleton<StudyNoteGenerationJobQueue>();
        services.AddSingleton<IStudyNoteGenerationJobQueue>(sp => sp.GetRequiredService<StudyNoteGenerationJobQueue>());
        services.AddHostedService<StudyNoteGenerationJobWorker>();
        services.AddHostedService<RefreshTokenCleanupService>();
        services.AddHttpClient<IAiEmbeddingService, NvidiaEmbeddingService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(60);
        });
        services.AddHttpClient<IStudyNoteAiService, GeminiStudyNoteAiService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(120);
        });
        services.AddHttpClient<IYoutubeSearchService, YouTubeSearchService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddHttpClient<IImageStorageService, CloudinaryImageStorageService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(60);
        });

        return services;
    }
}
