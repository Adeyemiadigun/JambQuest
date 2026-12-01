using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class StudyNoteRepository : Repository<StudyNote>, IStudyNoteRepository
{
    public StudyNoteRepository(AppDbContext db) : base(db) { }

    public Task<StudyNote?> GetBySubtopicIdAsync(int subtopicId, CancellationToken ct = default) =>
        Db.StudyNotes
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.SubtopicId == subtopicId, ct);

    public Task<StudyNote?> GetTrackedBySubtopicIdAsync(int subtopicId, CancellationToken ct = default) =>
        Db.StudyNotes
            .FirstOrDefaultAsync(n => n.SubtopicId == subtopicId, ct);
}
