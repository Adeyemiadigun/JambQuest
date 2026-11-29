namespace JamQuest.Application.Interfaces;

public interface IQuestionModelRepository
{
    Task<List<QuestionModel>> GetAllAsync(CancellationToken ct = default);
    Task<List<QuestionModel>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default);
    Task<PagedResult<QuestionModelDto>> GetPagedBySubjectIdAsync(int subjectId, int page, int pageSize, CancellationToken ct = default);
    Task<QuestionModel?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<QuestionModel> models, CancellationToken ct = default);
    Task DeleteBySubjectIdAsync(int subjectId, CancellationToken ct = default);
}
