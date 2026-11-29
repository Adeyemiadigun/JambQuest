namespace JamQuest.Application.Interfaces;

public interface ISubjectRepository
{
    Task<List<Subject>> GetAllActiveAsync(CancellationToken ct = default);
    Task<Subject?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Subject?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task AddAsync(Subject subject, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
