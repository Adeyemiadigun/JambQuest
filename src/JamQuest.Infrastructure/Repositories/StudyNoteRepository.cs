using JamQuest.Application.DTOs;
using JamQuest.Application.Interfaces;
using JamQuest.Domain.Entities;
using JamQuest.Domain.Services;
using JamQuest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JamQuest.Infrastructure.Repositories;

internal sealed class StudyNoteRepository : Repository<StudyNote>, IStudyNoteRepository
{
    public StudyNoteRepository(AppDbContext db) : base(db) { }

    public Task<StudyNote?> GetByTopicIdAsync(int topicId, CancellationToken ct = default) =>
        Db.StudyNotes
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.TopicId == topicId, ct);

    public Task<StudyNote?> GetTrackedByTopicIdAsync(int topicId, CancellationToken ct = default) =>
        Db.StudyNotes
            .FirstOrDefaultAsync(n => n.TopicId == topicId, ct);

    public Task<StudyNote?> GetPublishedByTopicIdAsync(int topicId, CancellationToken ct = default) =>
        Db.StudyNotes
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.TopicId == topicId && n.Status == StudyNoteStatus.Published, ct);

    public async Task<IReadOnlyList<int>> GetPublishedTopicIdsAsync(CancellationToken ct = default) =>
        await Db.StudyNotes
            .AsNoTracking()
            .Where(n => n.Status == StudyNoteStatus.Published)
            .Select(n => n.TopicId)
            .Distinct()
            .ToListAsync(ct);

    public async Task<PagedResult<StudyNoteReviewItemDto>> GetReviewQueueAsync(
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        // Borderline notes always queue; drafts queue once graded (the pipeline
        // outcome for a low score). Ungraded drafts (e.g. a rejected manual note)
        // stay reachable through the admin any-status read by topic.
        var query = Db.StudyNotes
            .AsNoTracking()
            .Where(n => n.Status == StudyNoteStatus.NeedsReview
                || (n.Status == StudyNoteStatus.Draft && n.AiGrade != null));

        var totalCount = await query.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await query
            .OrderByDescending(n => n.UpdatedAt)
            .ThenBy(n => n.TopicId)
            .Select(n => new StudyNoteReviewItemDto(
                n.TopicId,
                n.Topic.Name,
                n.Topic.Subject.Name,
                n.Status,
                n.AiGrade,
                n.AiGradeBreakdownJson,
                n.SuggestedVideosJson,
                n.Title))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<StudyNoteReviewItemDto>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<StudyNoteGenerationContext?> BuildGenerationContextAsync(
        int topicId,
        int? userId,
        int sampleCount,
        string? focusText = null,
        CancellationToken ct = default)
    {
        var topic = await Db.Topics
            .AsNoTracking()
            .Include(t => t.Subject)
            .FirstOrDefaultAsync(t => t.Id == topicId, ct);

        if (topic is null) return null;

        var prerequisiteNames = await Db.TopicPrerequisites
            .AsNoTracking()
            .Where(p => p.TopicId == topicId)
            .OrderByDescending(p => p.Strength)
            .ThenBy(p => p.PrerequisiteTopic.Name)
            .Select(p => p.PrerequisiteTopic.Name)
            .ToListAsync(ct);

        // Grounding sample: explained questions first (they carry the teaching
        // signal), then Id for stability. The domain guarantees exactly one
        // correct option per question, so the correct-answer projection is total.
        var sampleQuestions = await Db.Questions
            .AsNoTracking()
            .Where(q => q.TopicId == topicId)
            .OrderByDescending(q => !string.IsNullOrEmpty(q.Explanation))
            .ThenBy(q => q.Id)
            .Take(Math.Max(sampleCount, 0))
            .Select(q => new SampleQuestion(
                q.QuestionText,
                q.Options.Where(o => o.IsCorrect).Select(o => o.OptionText).FirstOrDefault()!,
                q.Explanation,
                q.DiagramDescription))
            .ToListAsync(ct);

        PersonalStudyContext? personal = null;

        if (userId is int uid)
        {
            var bestScore = await Db.TopicMasteries
                .AsNoTracking()
                .Where(m => m.UserId == uid && m.TopicId == topicId)
                .Select(m => (double?)m.BestScore)
                .FirstOrDefaultAsync(ct);

            var attemptsInTopic = await Db.Attempts
                .AsNoTracking()
                .CountAsync(a => a.UserId == uid && a.TopicId == topicId && a.CompletedAt.HasValue, ct);

            var topErrorCategories = await Db.AttemptAnswerErrorTags
                .AsNoTracking()
                .Where(t => t.UserId == uid
                    && t.AttemptAnswer.Attempt.UserId == uid
                    && t.AttemptAnswer.Attempt.TopicId == topicId)
                .GroupBy(t => t.Category)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key)
                .Select(g => g.Key)
                .Take(3)
                .ToListAsync(ct);

            var missedStems = await Db.AttemptAnswers
                .AsNoTracking()
                .Where(a => a.Attempt.UserId == uid
                    && a.Attempt.TopicId == topicId
                    && a.Attempt.CompletedAt.HasValue
                    && !a.IsCorrect
                    && a.Question.TopicId == topicId)
                .OrderByDescending(a => a.Attempt.CompletedAt)
                .ThenByDescending(a => a.Id)
                .Select(a => a.Question.QuestionText)
                .Take(5)
                .ToListAsync(ct);

            personal = new PersonalStudyContext(
                bestScore,
                attemptsInTopic,
                topErrorCategories,
                missedStems.Select(TrimStem).ToList(),
                focusText);
        }

        return new StudyNoteGenerationContext(
            topic.Id,
            topic.SubjectId,
            topic.Subject.Name,
            topic.Name,
            prerequisiteNames,
            sampleQuestions,
            personal);
    }

    public Task<bool> IsSavedAsync(int userId, int topicId, CancellationToken ct = default) =>
        Db.StudentSavedStudyNotes
            .AsNoTracking()
            .AnyAsync(s => s.UserId == userId && s.TopicId == topicId, ct);

    // Adds only; the caller commits through IUnitOfWork, as with every other
    // repository in this codebase. Callers check IsSavedAsync first — the
    // (UserId, TopicId) unique index is the backstop.
    public Task SaveAsync(StudentSavedStudyNote save, CancellationToken ct = default)
    {
        Db.StudentSavedStudyNotes.Add(save);
        return Task.CompletedTask;
    }

    public async Task RemoveSaveAsync(int userId, int topicId, CancellationToken ct = default)
    {
        var save = await Db.StudentSavedStudyNotes
            .FirstOrDefaultAsync(s => s.UserId == userId && s.TopicId == topicId, ct);

        if (save is not null)
            Db.StudentSavedStudyNotes.Remove(save);
    }

    public async Task<IReadOnlyList<(int TopicId, string TopicName, string SubjectName)>> GetSavedTopicsAsync(
        int userId,
        CancellationToken ct = default)
    {
        var rows = await Db.StudentSavedStudyNotes
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .Join(
                Db.StudyNotes.AsNoTracking().Where(n => n.Status == StudyNoteStatus.Published),
                save => save.TopicId,
                note => note.TopicId,
                (save, note) => new { save, note })
            .OrderByDescending(x => x.save.CreatedAtUtc)
            .ThenBy(x => x.save.TopicId)
            .Select(x => new
            {
                TopicId = x.save.TopicId,
                TopicName = x.save.Topic.Name,
                SubjectName = x.save.Topic.Subject.Name
            })
            .ToListAsync(ct);

        return rows.Select(r => (r.TopicId, r.TopicName, r.SubjectName)).ToList();
    }

    private static string TrimStem(string questionText) =>
        questionText.Length > 300 ? questionText[..300] : questionText;
}
