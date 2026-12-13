namespace JamQuest.Application.Features.Syllabus.Queries;

public record GetSyllabusQuery : IRequest<List<SubjectDto>>;

public class GetSyllabusQueryHandler : IRequestHandler<GetSyllabusQuery, List<SubjectDto>>
{
    private readonly ISubjectRepository _subjectRepository;
    private readonly IStudyNoteRepository _studyNoteRepository;

    public GetSyllabusQueryHandler(ISubjectRepository subjectRepository, IStudyNoteRepository studyNoteRepository)
    {
        _subjectRepository = subjectRepository;
        _studyNoteRepository = studyNoteRepository;
    }

    public async Task<List<SubjectDto>> Handle(GetSyllabusQuery query, CancellationToken ct)
    {
        var syllabus = await _subjectRepository.GetActiveSyllabusAsync(ct);
        var publishedTopicIds = await _studyNoteRepository.GetPublishedTopicIdsAsync(ct) ?? [];
        var published = publishedTopicIds.ToHashSet();

        return syllabus
            .Select(subject => subject with
            {
                Topics = subject.Topics
                    .Select(topic => published.Contains(topic.Id)
                        ? topic with { HasPublishedStudyNote = true }
                        : topic)
                    .ToList(),
            })
            .ToList();
    }
}
