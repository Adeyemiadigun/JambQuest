namespace JamQuest.Application.DTOs;

public record SubjectDto(int Id, string Name, string Code, int OrderIndex, List<TopicDto> Topics);
public record TopicDto(int Id, string Name, int OrderIndex, List<SubtopicDto> Subtopics);
public record SubtopicDto(int Id, string Name, int OrderIndex, int QuestionCount);
