using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

public class UserStreakRepository : IUserStreakRepository
{
    private readonly AppDbContext _db;

    public UserStreakRepository(AppDbContext db) => _db = db;

    public Task<UserStreak?> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
        _db.UserStreaks.FirstOrDefaultAsync(s => s.UserId == userId, ct);

    public Task AddAsync(UserStreak streak, CancellationToken ct = default)
    {
        _db.UserStreaks.Add(streak);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
