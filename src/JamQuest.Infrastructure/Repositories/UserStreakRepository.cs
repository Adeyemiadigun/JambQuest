using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class UserStreakRepository : Repository<UserStreak>, IUserStreakRepository
{
    public UserStreakRepository(AppDbContext db) : base(db) { }

    public Task<UserStreak?> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        Db.UserStreaks.FirstOrDefaultAsync(s => s.UserId == userId, ct);

    public Task<UserStreak?> GetByUserIdReadOnlyAsync(int userId, CancellationToken ct = default) =>
        Db.UserStreaks.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct);
}
