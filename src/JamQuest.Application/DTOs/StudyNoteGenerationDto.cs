namespace JamQuest.Application.DTOs;

/// <summary>A personal (per-student) study note as shown in the student's revision library.</summary>
public record StudentStudyNoteDto(int Id,int UserId,int TopicId,string Title,string Content,string? KeyConcepts,string? KeyFormulas,string? WorkedExample,string? VideoUrl,string? SuggestedVideosJson,string? SuggestedSearchQuery,string Status,int? AiGrade,string? ErrorMessage,DateTime CreatedAtUtc,DateTime? CompletedAtUtc,string? RequestFocus = null);

/// <summary>One AI study-note generation job, for worker/admin status reporting.</summary>
public record StudyNoteJobDto(Guid JobId,string Kind,int TopicId,int? StudentStudyNoteId,int RequestedByUserId,string Status,int AttemptCount,int? FinalScore,string? Error,DateTime EnqueuedAtUtc,DateTime? StartedAtUtc,DateTime? CompletedAtUtc);

/// <summary>One shared note awaiting admin review (needs_review or graded draft), for the review queue.</summary>
public record StudyNoteReviewItemDto(int TopicId,string TopicName,string SubjectName,string Status,int? AiGrade,string? AiGradeBreakdownJson,string? SuggestedVideosJson,string Title);

/// <summary>
/// One revision-library item as shown on the student's "My revision" page.
/// <c>Kind</c> is <c>"personal"</c> (the student's own generated note, with
/// <c>NoteId</c> set) or <c>"saved"</c> (a bookmarked shared note, <c>NoteId</c>
/// null, linking to the topic page). <c>Status</c> is the note's lifecycle
/// status: <c>processing|ready|failed</c> for personal items, <c>published</c>
/// for saved items.
/// </summary>
public record RevisionLibraryItemDto(string Kind,int TopicId,string TopicName,string SubjectName,int? NoteId,string Title,string Status,DateTime UpdatedAtUtc,string? RequestFocus = null);
