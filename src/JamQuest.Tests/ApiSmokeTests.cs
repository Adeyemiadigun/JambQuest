using System.Net;
using System.Text.Json;
using FluentAssertions;
using JamQuest.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace JamQuest.Tests;

internal sealed class NoOpDatabaseInitializer : IDatabaseInitializer
{
    public Task InitializeAsync(CancellationToken ct = default) => Task.CompletedTask;
}

public sealed class JamQuestApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Port=5432;Database=jamquest;Username=jamquest;Password=jamquest");
        builder.UseSetting("ConnectionStrings:Default", "Host=localhost;Port=5432;Database=jamquest;Username=jamquest;Password=jamquest");
        builder.UseSetting("Jwt:Key", "smoke-test-jwt-signing-key-at-least-32-bytes-long");
        builder.UseSetting("Jwt:Issuer", "JamQuest.Tests");
        builder.UseSetting("Jwt:Audience", "JamQuest.Tests");
        builder.UseSetting("Database:AutoMigrateOnStartup", "false");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Port=5432;Database=jamquest;Username=jamquest;Password=jamquest",
                ["ConnectionStrings:Default"] = "Host=localhost;Port=5432;Database=jamquest;Username=jamquest;Password=jamquest",
                ["Database:AutoMigrateOnStartup"] = "false",
                ["Jwt:Key"] = "smoke-test-jwt-signing-key-at-least-32-bytes-long",
                ["Jwt:Issuer"] = "JamQuest.Tests",
                ["Jwt:Audience"] = "JamQuest.Tests"
            });
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDatabaseInitializer>();
            services.AddScoped<IDatabaseInitializer, NoOpDatabaseInitializer>();
        });
    }
}

public class ApiSmokeTests : IClassFixture<JamQuestApiFactory>
{
    private readonly JamQuestApiFactory _factory;

    public ApiSmokeTests(JamQuestApiFactory factory) => _factory = factory;

    [Fact]
    public async Task HealthCheck_ReturnsStructuredJsonOk_WithCorrelationIdAndSecurityHeaders()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Should().ContainKey("X-Correlation-ID");
        response.Headers.Should().ContainKey("X-Content-Type-Options");
        response.Headers.Should().ContainKey("X-Frame-Options");

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("status").GetString().Should().Be("Healthy");
    }

    [Fact]
    public async Task CorrelationIdMiddleware_SanitizesUnsafeIncomingHeader()
    {
        var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("X-Correlation-ID", "bad header!@#$%");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var echoed = response.Headers.GetValues("X-Correlation-ID").Single();
        echoed.Should().NotBe("bad header!@#$%");
        echoed.Should().MatchRegex("^[A-Za-z0-9._-]{1,64}$");
    }

    [Fact]
    public async Task SwaggerJson_ReturnsOk()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var document = await response.Content.ReadAsStringAsync();
        document.Should().Contain("\"securitySchemes\"").And.Contain("Bearer");
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/syllabus");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
