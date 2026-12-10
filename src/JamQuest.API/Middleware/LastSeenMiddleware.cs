using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using JamQuest.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace JamQuest.API.Middleware;

/// <summary>
/// Records "last seen" for authenticated users. A write on every request would be
/// wasteful, so activity is throttled per user: the first request after a quiet
/// window persists <see cref="JamQuest.Domain.Entities.User.LastActiveAt"/>, and
/// subsequent requests are answered from memory until the window elapses again.
/// </summary>
public sealed class LastSeenMiddleware(
    RequestDelegate next,
    IMemoryCache cache,
    ILogger<LastSeenMiddleware> logger)
{
    /// <summary>Minimum gap between persisted heartbeats for one user.</summary>
    public static readonly TimeSpan ThrottleWindow = TimeSpan.FromMinutes(5);

    private static readonly MemoryCacheEntryOptions CacheEntryOptions = new()
    {
        AbsoluteExpirationRelativeToNow = ThrottleWindow
    };

    public async Task InvokeAsync(HttpContext context)
    {
        await RecordActivityAsync(context);
        await next(context);
    }

    private async Task RecordActivityAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated != true) return;

        var rawUserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(rawUserId, out var userId) || userId <= 0) return;

        var cacheKey = $"lastseen:{userId}";
        if (cache.TryGetValue(cacheKey, out _)) return;

        try
        {
            var users = context.RequestServices.GetRequiredService<IUserRepository>();
            var unitOfWork = context.RequestServices.GetRequiredService<IUnitOfWork>();

            var user = await users.GetByIdAsync(userId, context.RequestAborted);
            if (user is null) return;

            var utcNow = DateTime.UtcNow;
            if (user.LastActiveAt is null || utcNow - user.LastActiveAt.Value >= ThrottleWindow)
            {
                user.RecordActivity(utcNow);
                await unitOfWork.CommitAsync(context.RequestAborted);
            }

            cache.Set(cacheKey, true, CacheEntryOptions);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The caller went away before the heartbeat could be persisted. Not an error.
        }
        catch (Exception ex)
        {
            // Activity tracking must never break the request it is observing.
            logger.LogDebug(ex, "Last-seen heartbeat failed for user {UserId}.", userId);
        }
    }
}
