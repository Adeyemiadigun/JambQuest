namespace JamQuest.Application.Interfaces;

public interface ISubjectRepository
{
    Task<List<Subject>> GetAllActiveAsync(CancellationToken ct = default);
    Task<List<Subject>> GetByIdsAsync(IReadOnlyCollection<int> subjectIds, CancellationToken ct = default);
    Task<List<SubjectDto>> GetActiveSyllabusAsync(CancellationToken ct = default);
    Task<Subject?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Subject?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<bool> TopicBelongsToSubjectAsync(int subjectId, int topicId, CancellationToken ct = default);
    Task<int> GetNextOrderIndexAsync(CancellationToken ct = default);
    Task AddAsync(Subject subject, CancellationToken ct = default);
}