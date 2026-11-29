namespace JamQuest.Application.Features.Syllabus.Queries;

public record GetSyllabusQuery : IRequest<List<SubjectDto>>;

public class GetSyllabusQueryHandler : IRequestHandler<GetSyllabusQuery, List<SubjectDto>>
{
    private readonly ISubjectRepository _subjectRepository;

    public GetSyllabusQueryHandler(ISubjectRepository subjectRepository)
    {
        _subjectRepository = subjectRepository;
    }

    public Task<List<SubjectDto>> Handle(GetSyllabusQuery query, CancellationToken ct) =>
        _subjectRepository.GetActiveSyllabusAsync(ct);
}
