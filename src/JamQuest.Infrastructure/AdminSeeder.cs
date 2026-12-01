using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace JamQuest.Infrastructure;

public interface IAdminSeeder
{
    Task SeedAsync(CancellationToken ct = default);
}

public sealed class AdminSeeder(
    IOptions<SeedAdminOptions> options,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    ILogger<AdminSeeder> logger) : IAdminSeeder
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        var seedOptions = options.Value;
        if (string.IsNullOrWhiteSpace(seedOptions.Email) || string.IsNullOrWhiteSpace(seedOptions.Password))
        {
            logger.LogInformation("Admin seeding skipped because SeedAdmin credentials are not configured.");
            return;
        }

        var email = seedOptions.Email.Trim().ToLowerInvariant();
        var existing = await userRepository.GetByEmailAsync(email, ct);
        if (existing is not null)
        {
            logger.LogInformation(
                "Admin seeding skipped because configured admin user (UserId: {UserId}) already exists.",
                existing.Id);
            return;
        }

        var user = new User(email, passwordHasher.Hash(seedOptions.Password), UserRoles.Admin);
        await userRepository.AddAsync(user, ct);

        try
        {
            await unitOfWork.CommitAsync(ct);
            logger.LogInformation("Seeded initial admin user (UserId: {UserId}).", user.Id);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            logger.LogInformation("Admin seeding skipped due to concurrent initialization by another replica.");
        }
    }
}
