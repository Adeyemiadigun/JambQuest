namespace JamQuest.Application.DTOs;

/// <summary>A personal (per-student) study note as shown in the student's revision library.</summary>
public record StudentStudyNoteDto(int Id,int UserId,int TopicId,string Title,string Content,string? KeyConcepts,string? KeyFormulas,string? WorkedExample,string? VideoUrl,string? SuggestedVideosJson,string? SuggestedSearchQuery,string Status,int? AiGrade,string? ErrorMessage,DateTime CreatedAtUtc,DateTime? CompletedAtUtc);

/// <summary>One AI study-note generation job, for worker/admin status reporting.</summary>
public record StudyNoteJobDto(Guid JobId,string Kind,int TopicId,int? StudentStudyNoteId,int RequestedByUserId,string Status,int AttemptCount,int? FinalScore,string? Error,DateTime EnqueuedAtUtc,DateTime? StartedAtUtc,DateTime? CompletedAtUtc);

/// <summary>One shared note awaiting admin review (needs_review or graded draft), for the review queue.</summary>
public record StudyNoteReviewItemDto(int TopicId,string TopicName,string SubjectName,string Status,int? AiGrade,string? AiGradeBreakdownJson,string? SuggestedVideosJson,string Title);
