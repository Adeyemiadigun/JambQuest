namespace JamQuest.Application.Features.Syllabus.Queries;

public record GetSyllabusQuery : IRequest<List<SubjectDto>>;

public class GetSyllabusQueryHandler : IRequestHandler<GetSyllabusQuery, List<SubjectDto>>
{
    private readonly ISubjectRepository _subjectRepository;

    public GetSyllabusQueryHandler(ISubjectRepository subjectRepository)
    {
        _subjectRepository = subjectRepository;
    }

    public async Task<List<SubjectDto>> Handle(GetSyllabusQuery query, CancellationToken ct)
    {
        var subjects = await _subjectRepository.GetAllActiveAsync(ct);
        return subjects.Select(s => new SubjectDto(
            s.Id,
            s.Name,
            s.Code,
            s.OrderIndex,
            s.Topics.OrderBy(t => t.OrderIndex).Select(t => new TopicDto(
                t.Id,
                t.Name,
                t.OrderIndex,
                t.Subtopics.OrderBy(st => st.OrderIndex).Select(st => new SubtopicDto(
                    st.Id,
                    st.Name,
                    st.OrderIndex,
                    st.Questions.Count
                )).ToList()
            )).ToList()
        )).ToList();
    }
}
