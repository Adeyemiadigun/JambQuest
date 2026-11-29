namespace JamQuest.Application.Interfaces;

public interface IQuestionModelRepository
{
    Task<List<QuestionModel>> GetAllAsync(CancellationToken ct = default);
    Task<List<QuestionModel>> GetBySubjectIdAsync(int subjectId, CancellationToken ct = default);
    Task<QuestionModel?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<QuestionModel> models, CancellationToken ct = default);
    Task DeleteAllAsync(CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
