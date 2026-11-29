using JamQuest.Application.Features.Auth.Interfaces;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using JamQuest.Infrastructure.Repositories;
using JamQuest.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JamQuest.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? "Host=localhost;Port=5432;Database=jamquest;Username=jamquest;Password=jamquest";

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ISubjectRepository, SubjectRepository>();
        services.AddScoped<IQuestionRepository, QuestionRepository>();
        services.AddScoped<IAttemptRepository, AttemptRepository>();
        services.AddScoped<ISubtopicMasteryRepository, SubtopicMasteryRepository>();
        services.AddScoped<IUserStreakRepository, UserStreakRepository>();
        services.AddScoped<IStudyNoteRepository, StudyNoteRepository>();
        services.AddScoped<IQuestionReportRepository, QuestionReportRepository>();
        services.AddScoped<ITopicTrendRepository, TopicTrendRepository>();
        services.AddScoped<IQuestionModelRepository, QuestionModelRepository>();
        services.AddScoped<IStudentTopicInsightRepository, StudentTopicInsightRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IAuthService, JwtService>();
        services.AddHttpClient<IAiEmbeddingService, NvidiaEmbeddingService>();

        return services;
    }
}
