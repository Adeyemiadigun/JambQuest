namespace JamQuest.Application.DTOs;

public record SubjectDto(int Id, string Name, string Code, int OrderIndex, int QuestionCount, List<TopicDto> Topics);
public record TopicDto(int Id, string Name, int OrderIndex, int QuestionCount, bool HasPublishedStudyNote = false);