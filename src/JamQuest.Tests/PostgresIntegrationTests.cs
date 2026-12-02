using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Analytics.Commands;
using JamQuest.Application.Features.Attempts.Commands;
using JamQuest.Application.Features.Attempts.Queries;
using JamQuest.Application.Features.Mocks.Commands;
using JamQuest.Application.Features.Mocks.Queries;
using JamQuest.Application.Features.QuestionBank.Commands;
using JamQuest.Application.Features.Questions.Queries;
using JamQuest.Domain.Entities;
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

            tables.Should().Contain(["Subjects", "Topics", "Questions", "Attempts", "TopicTrends"]);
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

        var firstTopicId = questions.First().TopicId;
        var delivered = await new GetQuestionsForTopicQueryHandler(questionRepository)
            .Handle(new GetQuestionsForTopicQuery(firstTopicId), CancellationToken.None);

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

    [DockerFact]
    public async Task Attempt_Submit_Dashboard_And_SubjectWideSmartRetake_WithSiblings()
    {
        await using var db = fixture.CreateDbContext();
        await db.Database.MigrateAsync();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var user = new User($"retake-{suffix}@jamquest.app", "hash", UserRoles.Student);
        var physics = new Subject($"Physics-{suffix}", $"P{suffix[..5].ToUpperInvariant()}", 901);
        var chemistry = new Subject($"Chemistry-{suffix}", $"C{suffix[..5].ToUpperInvariant()}", 902);
        db.Users.Add(user);
        db.Subjects.AddRange(physics, chemistry);
        await db.SaveChangesAsync();

        var phyTopic = new Topic(physics.Id, "Kinematics", 1);
        var chmTopic = new Topic(chemistry.Id, "Acids", 1);
        db.Topics.AddRange(phyTopic, chmTopic);
        await db.SaveChangesAsync();

        var phyQuestions = Enumerable.Range(1, 6).Select(i => new Question(
            phyTopic.Id,
            $"Physics Q{i} ({suffix})",
            "Explanation",
            null,
            "medium",
            2020 + i,
            "JAMB",
            $"PHY-{suffix}-{i}",
            i == 6,
            null,
            [new("A", "Correct", true), new("B", "Wrong", false)])).ToList();

        var chmQuestion = new Question(
            chmTopic.Id,
            $"Chemistry Q1 ({suffix})",
            "Explanation",
            null,
            "medium",
            2023,
            "JAMB",
            $"CHM-{suffix}-1",
            false,
            null,
            [new("A", "Correct", true), new("B", "Wrong", false)]);

        db.Questions.AddRange(phyQuestions);
        db.Questions.Add(chmQuestion);
        await db.SaveChangesAsync();

        // Link phyQuestions[0] and phyQuestions[1] as siblings via a shared QuestionModel.
        var model = new QuestionModel(physics.Id, "Kinematics Model", "Shared sibling model", 2021, 2022, 1.0, "{}");
        db.QuestionModels.Add(model);
        await db.SaveChangesAsync();
        db.QuestionModelInstances.AddRange(
            new QuestionModelInstance(model.Id, phyQuestions[0].Id, 2021, "exact"),
            new QuestionModelInstance(model.Id, phyQuestions[1].Id, 2022, "numbers"));

        // Seed a cross-subject active mistake in Chemistry that MUST NOT leak into Physics Smart Retake.
        db.MistakeBankEntries.Add(new MistakeBankEntry(user.Id, chmQuestion.Id, chmTopic.Id, DateTime.UtcNow));
        await db.SaveChangesAsync();

        var subjectRepo = new SubjectRepository(db);
        var questionRepo = new QuestionRepository(db);
        var attemptRepo = new AttemptRepository(db);
        var masteryRepo = new TopicMasteryRepository(db);
        var streakRepo = new UserStreakRepository(db);
        var mistakeRepo = new MistakeBankRepository(db);
        var mockRepo = new UtmeMockRepository(db);
        var prereqRepo = new TopicPrerequisiteRepository(db);
        var errorTagRepo = new AttemptErrorTagRepository(db);
        var unitOfWork = new UnitOfWork(db);

        // Start & submit a failed Physics attempt (miss phyQuestions[0]).
        var started = await new StartAttemptCommandHandler(subjectRepo, questionRepo, attemptRepo, unitOfWork)
            .Handle(new StartAttemptCommand(user.Id, physics.Id, phyTopic.Id, 30, 5), CancellationToken.None);

        var assigned = await new GetAttemptQuestionsQueryHandler(attemptRepo)
            .Handle(new GetAttemptQuestionsQuery(user.Id, started.AttemptId, 1, 50), CancellationToken.None);
        assigned.Items.Should().HaveCount(5);

        // Ensure phyQuestions[0] is missed by submitting wrong options for all assigned questions.
        var wrongAnswers = assigned.Items
            .Select(q => new SubmitAnswerDto(q.Id, q.Options.Single(o => o.OptionLetter == "B").Id, 20))
            .ToList();

        var submitRes = await new SubmitAttemptAnswersCommandHandler(
                attemptRepo, questionRepo, masteryRepo, streakRepo, mistakeRepo, mockRepo, unitOfWork)
            .Handle(new SubmitAttemptAnswersCommand(user.Id, started.AttemptId, wrongAnswers), CancellationToken.None);
        submitRes.Passed.Should().BeFalse();

        // Dashboard SQL aggregations must succeed against real Postgres.
        var dashboard = await new GetDashboardQueryHandler(
                attemptRepo, masteryRepo, subjectRepo, prereqRepo, errorTagRepo)
            .Handle(new GetDashboardQuery(user.Id, physics.Id, null), CancellationToken.None);
        dashboard.TotalAttempts.Should().Be(1);
        dashboard.Topics.Should().ContainSingle(t => t.TopicId == phyTopic.Id);

        // Subject-wide Smart Retake (TopicId = null) must exclude Chemistry mistake and include Physics sibling.
        var retake = await new CreateSmartRetakeCommandHandler(
                attemptRepo, subjectRepo, mistakeRepo, questionRepo, unitOfWork)
            .Handle(new CreateSmartRetakeCommand(user.Id, started.AttemptId, physics.Id, null, 5, 30), CancellationToken.None);

        retake.Items.Should().NotContain(i => i.QuestionId == chmQuestion.Id);
        if (assigned.Items.Any(q => q.Id == phyQuestions[0].Id))
        {
            retake.Items.Should().Contain(i => i.QuestionId == phyQuestions[1].Id);
        }

        // Submitting the subject-wide Smart Retake must succeed without cross-subject InvalidQuestion error.
        var retakeAssigned = await new GetAttemptQuestionsQueryHandler(attemptRepo)
            .Handle(new GetAttemptQuestionsQuery(user.Id, retake.AttemptId, 1, 50), CancellationToken.None);
        var retakeAnswers = retakeAssigned.Items
            .Select(q => new SubmitAnswerDto(q.Id, q.Options.Single(o => o.OptionLetter == "A").Id, 15))
            .ToList();

        var retakeSubmit = await new SubmitAttemptAnswersCommandHandler(
                attemptRepo, questionRepo, masteryRepo, streakRepo, mistakeRepo, mockRepo, unitOfWork)
            .Handle(new SubmitAttemptAnswersCommand(user.Id, retake.AttemptId, retakeAnswers), CancellationToken.None);
        retakeSubmit.Passed.Should().BeTrue();
    }

    [DockerFact]
    public async Task UtmeMock_StartSubmitAndSiblingMistakeResolution_AndDurableJobPersistence()
    {
        await using var db = fixture.CreateDbContext();
        await db.Database.MigrateAsync();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var user = new User($"mock-{suffix}@jamquest.app", "hash", UserRoles.Student);
        db.Users.Add(user);

        // Ensure ENG, PHY, CHM, BIO subjects exist with enough questions for a 180-question mock.
        var eng = await db.Subjects.FirstOrDefaultAsync(s => s.Code == "ENG") ?? new Subject("English Language", "ENG", 10);
        var phy = await db.Subjects.FirstOrDefaultAsync(s => s.Code == "PHY") ?? new Subject("Physics", "PHY", 11);
        var chm = await db.Subjects.FirstOrDefaultAsync(s => s.Code == "CHM") ?? new Subject("Chemistry", "CHM", 12);
        var bio = await db.Subjects.FirstOrDefaultAsync(s => s.Code == "BIO") ?? new Subject("Biology", "BIO", 13);
        foreach (var s in new[] { eng, phy, chm, bio }.Where(s => s.Id == 0))
            db.Subjects.Add(s);
        await db.SaveChangesAsync();

        async Task<Topic> EnsureTopicWithQuestions(Subject subject, int needed)
        {
            var topic = new Topic(subject.Id, $"MockTopic-{suffix}", Random.Shared.Next(1000, 999999));
            db.Topics.Add(topic);
            await db.SaveChangesAsync();

            var qs = Enumerable.Range(1, needed).Select(i => new Question(
                topic.Id,
                $"{subject.Code} Mock Q{i} ({suffix})",
                "Exp",
                null,
                "medium",
                2024,
                "JAMB",
                $"MOCK-{subject.Code}-{suffix}-{i}",
                false,
                null,
                [new("A", "Right", true), new("B", "Wrong", false)])).ToList();
            db.Questions.AddRange(qs);
            await db.SaveChangesAsync();
            return topic;
        }

        await EnsureTopicWithQuestions(eng, 60);
        var phyTopic = await EnsureTopicWithQuestions(phy, 40);
        await EnsureTopicWithQuestions(chm, 40);
        await EnsureTopicWithQuestions(bio, 40);

        // Durable QuestionModelJob persistence check
        var job = new QuestionModelJob(phy.Id, 0.85, DateTime.UtcNow);
        db.QuestionModelJobs.Add(job);
        await db.SaveChangesAsync();
        (await db.QuestionModelJobs.AsNoTracking().SingleAsync(j => j.Id == job.Id)).Status.Should().Be("queued");

        var subjectRepo = new SubjectRepository(db);
        var questionRepo = new QuestionRepository(db);
        var attemptRepo = new AttemptRepository(db);
        var masteryRepo = new TopicMasteryRepository(db);
        var streakRepo = new UserStreakRepository(db);
        var mistakeRepo = new MistakeBankRepository(db);
        var mockRepo = new UtmeMockRepository(db);
        var unitOfWork = new UnitOfWork(db);

        var started = await new StartUtmeMockCommandHandler(subjectRepo, mockRepo, attemptRepo, unitOfWork)
            .Handle(new StartUtmeMockCommand(user.Id, [eng.Id, phy.Id, chm.Id, bio.Id], 280, 120, 42), CancellationToken.None);
        started.TotalQuestions.Should().Be(180);

        var page1 = await new GetAttemptQuestionsQueryHandler(attemptRepo)
            .Handle(new GetAttemptQuestionsQuery(user.Id, started.AttemptId, 1, 100), CancellationToken.None);
        var page2 = await new GetAttemptQuestionsQueryHandler(attemptRepo)
            .Handle(new GetAttemptQuestionsQuery(user.Id, started.AttemptId, 2, 100), CancellationToken.None);
        var allAssigned = page1.Items.Concat(page2.Items).ToList();
        allAssigned.Should().HaveCount(180);

        // Link an un-assigned PHY question (active mistake) to one of the assigned PHY questions as a sibling.
        var assignedPhyQ = await db.Questions.AsNoTracking()
            .FirstAsync(q => allAssigned.Select(a => a.Id).Contains(q.Id) && q.Topic.SubjectId == phy.Id);
        var unAssignedMistakeQ = new Question(
            phyTopic.Id,
            $"Original Mistake ({suffix})",
            "Exp",
            null,
            "medium",
            2023,
            "JAMB",
            $"MISTAKE-ORIG-{suffix}",
            false,
            null,
            [new("A", "Right", true), new("B", "Wrong", false)]);
        db.Questions.Add(unAssignedMistakeQ);
        await db.SaveChangesAsync();

        var siblingModel = new QuestionModel(phy.Id, $"Sibling-{suffix}", "Mock sibling model", 2023, 2024, 1.0, "{}");
        db.QuestionModels.Add(siblingModel);
        await db.SaveChangesAsync();
        db.QuestionModelInstances.AddRange(
            new QuestionModelInstance(siblingModel.Id, unAssignedMistakeQ.Id, 2023, "exact"),
            new QuestionModelInstance(siblingModel.Id, assignedPhyQ.Id, 2024, "numbers"));
        var activeMistake = new MistakeBankEntry(user.Id, unAssignedMistakeQ.Id, phyTopic.Id, DateTime.UtcNow.AddDays(-1));
        db.MistakeBankEntries.Add(activeMistake);
        await db.SaveChangesAsync();

        var mockAnswers = allAssigned
            .Select(q => new SubmitAnswerDto(q.Id, q.Options.Single(o => o.OptionLetter == "A").Id, 30))
            .ToList();

        var submitted = await new SubmitAttemptAnswersCommandHandler(
                attemptRepo, questionRepo, masteryRepo, streakRepo, mistakeRepo, mockRepo, unitOfWork)
            .Handle(new SubmitAttemptAnswersCommand(user.Id, started.AttemptId, mockAnswers), CancellationToken.None);

        submitted.MockSummary.Should().NotBeNull();
        submitted.MockSummary!.ProjectedScore.Should().Be(400);

        var summary = await new GetUtmeMockSummaryQueryHandler(mockRepo)
            .Handle(new GetUtmeMockSummaryQuery(user.Id, started.AttemptId), CancellationToken.None);
        summary.Should().NotBeNull();
        summary!.ProjectedScore.Should().Be(400);

        // Verify sibling question in UTME mock credited the active mistake!
        var refreshedMistake = await db.MistakeBankEntries.AsNoTracking().SingleAsync(m => m.Id == activeMistake.Id);
        refreshedMistake.ConsecutiveCorrect.Should().Be(1);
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
