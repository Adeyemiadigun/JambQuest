using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace JamQuest.Tests;

public sealed class JamQuestApiFactory : WebApplicationFactory<Program>
{
    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Port=5432;Database=jamquest;Username=jamquest;Password=jamquest",
                ["Jwt:Key"] = "smoke-test-jwt-signing-key-at-least-32-bytes-long",
                ["SeedAdmin:Email"] = "",
                ["SeedAdmin:Password"] = ""
            });
        });
        return base.CreateHost(builder);
    }
}

public class ApiSmokeTests : IClassFixture<JamQuestApiFactory>
{
    private readonly JamQuestApiFactory _factory;

    public ApiSmokeTests(JamQuestApiFactory factory) => _factory = factory;

    [Fact]
    public async Task HealthCheck_ReturnsOk_WithCorrelationIdAndSecurityHeaders()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Should().ContainKey("X-Correlation-ID");
        response.Headers.Should().ContainKey("X-Content-Type-Options");
        response.Headers.Should().ContainKey("X-Frame-Options");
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
