using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Analytics.Commands;
using JamQuest.Application.Features.QuestionBank.Commands;
using JamQuest.Application.Features.Questions.Queries;
using JamQuest.Infrastructure;
using JamQuest.Infrastructure.Data;
using JamQuest.Infrastructure.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace JamQuest.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres integration";
}

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly IContainer _container = new ContainerBuilder("postgres:16-alpine")
        .WithEnvironment("POSTGRES_USER", "jamquest")
        .WithEnvironment("POSTGRES_PASSWORD", "jamquest")
        .WithEnvironment("POSTGRES_DB", "jamquest_test")
        .WithPortBinding(5432, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("pg_isready -U jamquest -d jamquest_test"))
        .Build();

    public string ConnectionString =>
        $"Host={_container.Hostname};Port={_container.GetMappedPublicPort(5432)};" +
        "Database=jamquest_test;Username=jamquest;Password=jamquest";

    public AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
            })
            .Options;
        return new AppDbContext(options);
    }

    public async Task InitializeAsync() => await _container.StartAsync();

    public async Task DisposeAsync()
    {
        await _container.StopAsync();
        await _container.DisposeAsync();
    }
}

[Collection(PostgresCollection.Name)]
public class PostgresIntegrationTests(PostgresFixture fixture)
{
    [DockerFact]
    public async Task FreshDatabase_MigrateImportAnalyzeAndHideAnswers()
    {
        await using (var migrationDb = fixture.CreateDbContext())
        {
            await migrationDb.Database.MigrateAsync();

            var tables = await migrationDb.Database
                .SqlQueryRaw<string>("SELECT table_name::text FROM information_schema.tables WHERE table_schema = 'public'")
                .ToListAsync();

            tables.Should().Contain(["Subjects", "Topics", "Subtopics", "Questions", "Attempts", "TopicTrends"]);
        }

        await using var db = fixture.CreateDbContext();
        var subjectRepository = new SubjectRepository(db);
        var questionRepository = new QuestionRepository(db);
        var trendRepository = new TopicTrendRepository(db);
        var unitOfWork = new UnitOfWork(db);

        var importHandler = new ImportQuestionBankCommandHandler(subjectRepository, questionRepository, unitOfWork);
        var bank = LoadPhysicsBank();

        var importedCount = await importHandler.Handle(new ImportQuestionBankCommand(bank), CancellationToken.None);
        importedCount.Should().Be(292);

        var subject = await db.Subjects
            .AsNoTracking()
            .SingleAsync(s => s.Code == "PHY");
        subject.Name.Should().Be("Physics");

        var questions = await questionRepository.GetBySubjectIdAsync(subject.Id);
        questions.Should().HaveCount(292);
        questions.Should().OnlyContain(q => q.Options.Count(o => o.IsCorrect) == 1);
        questions.Should().OnlyContain(q => q.Explanation != null);

        var firstSubtopicId = questions.First().SubtopicId;
        var delivered = await new GetQuestionsForSubtopicQueryHandler(questionRepository)
            .Handle(new GetQuestionsForSubtopicQuery(firstSubtopicId), CancellationToken.None);

        delivered.Items.Should().NotBeEmpty();
        delivered.Items.Should().OnlyContain(q => q.Explanation == null);
        typeof(QuestionOptionDto).GetProperties().Should().NotContain(p => p.Name == "IsCorrect");

        var trendCount = await new ComputeTopicTrendsCommandHandler(questionRepository, trendRepository, unitOfWork)
            .Handle(new ComputeTopicTrendsCommand(subject.Id), CancellationToken.None);

        trendCount.Should().BeGreaterThan(0);
        var trends = await db.TopicTrends.AsNoTracking().Where(t => t.SubjectId == subject.Id).ToListAsync();
        trends.Sum(t => t.QuestionCount).Should().Be(questions.Count(q => q.Year.HasValue));
        trends.Should().OnlyContain(t => t.RecurrenceRate > 0 && t.RecurrenceRate <= 100);

        var duplicateImportCount = await importHandler.Handle(new ImportQuestionBankCommand(bank), CancellationToken.None);
        duplicateImportCount.Should().Be(0);
    }

    [DockerFact]
    public async Task EndToEndHttp_AuthLifecycleReplayDetectionAndRbac()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = fixture.ConnectionString,
                        ["Jwt:Key"] = "integration-test-jwt-key-at-least-32-bytes-long",
                        ["Database:AutoMigrateOnStartup"] = "true"
                    });
                });
            });

        using var client = factory.CreateClient();

        // 1. Readiness health check passes against real Postgres
        var ready = await client.GetAsync("/health/ready");
        ready.StatusCode.Should().Be(HttpStatusCode.OK);

        // 2. Register student -> 201 Created with valid non-zero UserId
        var email = $"e2e-{Guid.NewGuid():N}@jamquest.app";
        var registerRes = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email, "StrongPass123!"));
        registerRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var auth = await registerRes.Content.ReadFromJsonAsync<AuthResponse>();
        auth.Should().NotBeNull();
        auth!.UserId.Should().BeGreaterThan(0);

        // 3. Duplicate registration -> 409 Conflict
        var dupRes = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email.ToUpperInvariant(), "StrongPass123!"));
        dupRes.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // 4. Student calling Admin endpoint -> 403 Forbidden
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        var adminRes = await client.GetAsync("/api/v1/admin/reports");
        adminRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 5. GET /api/v1/auth/me returns profile
        var meRes = await client.GetAsync("/api/v1/auth/me");
        meRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // 6. Refresh token rotation -> new token succeeds; replaying old token revokes entire session
        var refreshRes = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(auth.RefreshToken));
        refreshRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotated = await refreshRes.Content.ReadFromJsonAsync<AuthResponse>();
        rotated.Should().NotBeNull();

        // Replay old refresh token -> 401 AND revokes rotated token too!
        var replayRes = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(auth.RefreshToken));
        replayRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var rotatedAfterReplay = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(rotated!.RefreshToken));
        rotatedAfterReplay.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static QuestionBankImportDto LoadPhysicsBank()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", "jamb_physics_part_1_chapters_1_to_6.json");
        var json = File.ReadAllText(path);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        return JsonSerializer.Deserialize<QuestionBankImportDto>(json, options)
            ?? throw new InvalidOperationException("Could not load the Physics seed bank.");
    }
}
