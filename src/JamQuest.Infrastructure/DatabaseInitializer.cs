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
            await adminSeeder.SeedAsync(ct);
            return;
        }

        var timeoutSeconds = Math.Clamp(options.Value.StartupLockTimeoutSeconds, 1, 600);
        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);

        await dbContext.Database.OpenConnectionAsync(ct);
        var lockAcquired = false;

        try
        {
            while (!lockAcquired)
            {
                var acquired = await dbContext.Database
                    .SqlQueryRaw<bool>("SELECT pg_try_advisory_lock({0}) AS \"Value\"", StartupAdvisoryLockKey)
                    .SingleAsync(ct);

                if (acquired)
                {
                    lockAcquired = true;
                    break;
                }

                if (DateTime.UtcNow >= deadline)
                {
                    throw new TimeoutException(
                        $"Timed out after {timeoutSeconds}s waiting for PostgreSQL startup migration advisory lock.");
                }

                await Task.Delay(TimeSpan.FromMilliseconds(250), ct);
            }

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
