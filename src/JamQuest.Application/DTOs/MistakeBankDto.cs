namespace JamQuest.Application.DTOs;

public record MistakeBankItemDto(
    int Id,
    int QuestionId,
    string QuestionText,
    int TopicId,
    string TopicName,
    string Status,
    int ConsecutiveCorrect,
    int TimesMissed,
    int RelapseCount,
    DateTime FirstMissedAt,
    DateTime LastMissedAt,
    DateTime? LastCorrectAt,
    DateTime? ResolvedAt);

public record MistakeBankCountsDto(
    int ActiveCount,
    int ResolvedCount,
    int RelapseCount);
