using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

public class StudyNoteRepository : IStudyNoteRepository
{
    private readonly AppDbContext _db;

    public StudyNoteRepository(AppDbContext db) => _db = db;

    public Task<StudyNote?> GetBySubtopicIdAsync(int subtopicId, CancellationToken ct = default) =>
        _db.StudyNotes.FirstOrDefaultAsync(s => s.SubtopicId == subtopicId, ct);

    public Task AddAsync(StudyNote note, CancellationToken ct = default)
    {
        _db.StudyNotes.Add(note);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
