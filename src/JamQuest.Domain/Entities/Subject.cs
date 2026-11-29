namespace JamQuest.Domain.Entities;

public class Subject
{
    private Subject() { } // EF Core

    public Subject(string name, string code, int orderIndex)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Subject name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Subject code is required.", nameof(code));

        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        OrderIndex = orderIndex;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public int OrderIndex { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public ICollection<Topic> Topics { get; private set; } = new List<Topic>();

    public void UpdateDetails(string name, string code, int orderIndex, bool isActive)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Subject name is required.", nameof(name)) : name.Trim();
        Code = string.IsNullOrWhiteSpace(code) ? throw new ArgumentException("Subject code is required.", nameof(code)) : code.Trim().ToUpperInvariant();
        OrderIndex = orderIndex;
        IsActive = isActive;
    }
}
