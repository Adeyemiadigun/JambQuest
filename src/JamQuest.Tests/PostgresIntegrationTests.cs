using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using FluentAssertions;
using JamQuest.Application.DTOs;
using JamQuest.Application.Features.Analytics.Commands;
using JamQuest.Application.Features.QuestionBank.Commands;
using JamQuest.Application.Features.Questions.Queries;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure;
using JamQuest.Infrastructure.Data;
using JamQuest.Infrastructure.Options;
using JamQuest.Infrastructure.Repositories;
using JamQuest.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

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
        .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("database system is ready to accept connections"))
        .Build();

    public string ConnectionString =>
        $"Host={_container.Hostname};Port={_container.GetMappedPublicPort(5432)};" +
        "Database=jamquest_test;Username=jamquest;Password=jamquest";

    public AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString, npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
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

            tables.Should().Contain(new[] { "Subjects", "Topics", "Subtopics", "Questions", "Attempts", "TopicTrends" });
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

        var bankPartTwo = LoadPhysicsBank("jamb_physics_part_2_chapters_7_to_12.json");
        var importedPartTwoCount = await importHandler.Handle(new ImportQuestionBankCommand(bankPartTwo), CancellationToken.None);
        // Repeated JAMB stems are preserved; only the same exam reference + text is skipped.
        importedPartTwoCount.Should().Be(266);

        var bankPartThree = LoadPhysicsBank("jamb_physics_part_3_chapters_13_to_17.json");
        var importedPartThreeCount = await importHandler.Handle(new ImportQuestionBankCommand(bankPartThree), CancellationToken.None);
        importedPartThreeCount.Should().Be(276);

        var bankPartFour = LoadPhysicsBank("jamb_physics_part_4_chapters_18_to_24.json");
        var importedPartFourCount = await importHandler.Handle(new ImportQuestionBankCommand(bankPartFour), CancellationToken.None);
        importedPartFourCount.Should().Be(405);

        var bankPartFive = LoadPhysicsBank("jamb_physics_part_5_chapters_25_to_29.json");
        var importedPartFiveCount = await importHandler.Handle(new ImportQuestionBankCommand(bankPartFive), CancellationToken.None);
        importedPartFiveCount.Should().Be(397);

        var bankPartSix = LoadPhysicsBank("jamb_physics_part_6_chapters_30_to_32.json");
        var importedPartSixCount = await importHandler.Handle(new ImportQuestionBankCommand(bankPartSix), CancellationToken.None);
        importedPartSixCount.Should().Be(240);

        var subject = await db.Subjects
            .AsNoTracking()
            .SingleAsync(s => s.Code == "PHY");
        subject.Name.Should().Be("Physics");

        var questions = await questionRepository.GetBySubjectIdAsync(subject.Id);
        questions.Should().HaveCount(1876);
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

        var duplicatePartTwoImportCount = await importHandler.Handle(new ImportQuestionBankCommand(bankPartTwo), CancellationToken.None);
        duplicatePartTwoImportCount.Should().Be(0);

        var duplicatePartThreeImportCount = await importHandler.Handle(new ImportQuestionBankCommand(bankPartThree), CancellationToken.None);
        duplicatePartThreeImportCount.Should().Be(0);

        var duplicatePartFourImportCount = await importHandler.Handle(new ImportQuestionBankCommand(bankPartFour), CancellationToken.None);
        duplicatePartFourImportCount.Should().Be(0);

        var duplicatePartFiveImportCount = await importHandler.Handle(new ImportQuestionBankCommand(bankPartFive), CancellationToken.None);
        duplicatePartFiveImportCount.Should().Be(0);

        var duplicatePartSixImportCount = await importHandler.Handle(new ImportQuestionBankCommand(bankPartSix), CancellationToken.None);
        duplicatePartSixImportCount.Should().Be(0);
    }

    [DockerFact]
    public async Task FreshDatabase_InitializeAsyncCreatesAdminOnlyOnce()
    {
        await using var db = fixture.CreateDbContext();
        var seeder = new AdminSeeder(
            Options.Create(new SeedAdminOptions
            {
                Email = "Seed.Admin@Example.com",
                Password = "SeededAdmin123!"
            }),
            new UserRepository(db),
            new PasswordHasher(),
            new UnitOfWork(db),
            NullLogger<AdminSeeder>.Instance);

        var initializer = new DatabaseInitializer(db, seeder);

        await initializer.InitializeAsync();

        var seeded = await db.Users
            .AsNoTracking()
            .SingleAsync(u => u.Email == "seed.admin@example.com");
        seeded.Role.Should().Be(UserRoles.Admin);
        seeded.PasswordHash.Should().NotBeNullOrWhiteSpace();

        await initializer.InitializeAsync();

        var matchingUsers = await db.Users.CountAsync(u => u.Email == "seed.admin@example.com");
        matchingUsers.Should().Be(1);
    }

    private static QuestionBankImportDto LoadPhysicsBank(string fileName = "jamb_physics_part_1_chapters_1_to_6.json")
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", fileName);
        var json = File.ReadAllText(path);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        return JsonSerializer.Deserialize<QuestionBankImportDto>(json, options)
            ?? throw new InvalidOperationException("Could not load the Physics seed bank.");
    }
}
