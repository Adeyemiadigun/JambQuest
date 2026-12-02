namespace JamQuest.Application.DTOs;

public record TopicPrerequisiteDto(
    int TopicId,
    string TopicName,
    int PrerequisiteTopicId,
    string PrerequisiteTopicName,
    int Strength);

public record CreateTopicPrerequisiteRequest(int TopicId, int PrerequisiteTopicId, int Strength = 3);

public record WeakFoundationDto(
    int TopicId,
    string TopicName,
    int BestScore,
    int PrerequisiteTopicId,
    string PrerequisiteTopicName,
    int PrerequisiteBestScore,
    int Strength,
    string Advice);
