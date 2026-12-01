using JamQuest.Infrastructure.Data;
using JamQuest.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JamQuest.Infrastructure;

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken ct = default);
}

public sealed class DatabaseInitializer(
    AppDbContext dbContext,
    IAdminSeeder adminSeeder,
    IOptions<DatabaseOptions> options,
    ILogger<DatabaseInitializer> logger) : IDatabaseInitializer
{
    // Arbitrary constant 64-bit PostgreSQL advisory lock key unique to JamQuest startup initialization.
    private const long StartupAdvisoryLockKey = 742190315221L;

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        if (!options.Value.AutoMigrateOnStartup)
        {
            logger.LogInformation("Database auto-migration on startup is disabled.");
            return;
        }

        await dbContext.Database.OpenConnectionAsync(ct);
        var lockAcquired = false;

        try
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_lock({0});",
                [StartupAdvisoryLockKey],
                ct);
            lockAcquired = true;

            await dbContext.Database.MigrateAsync(ct);
            await adminSeeder.SeedAsync(ct);
        }
        finally
        {
            if (lockAcquired)
            {
                try
                {
                    await dbContext.Database.ExecuteSqlRawAsync(
                        "SELECT pg_advisory_unlock({0});",
                        [StartupAdvisoryLockKey],
                        CancellationToken.None);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to explicitly release PostgreSQL startup advisory lock; closing connection will release it.");
                }
            }

            await dbContext.Database.CloseConnectionAsync();
        }
    }
}
