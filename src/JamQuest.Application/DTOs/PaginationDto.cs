namespace JamQuest.Application.DTOs;

public record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalCount, int TotalPages)
{
    public static PagedResult<T> Empty(int page, int pageSize) => new(new List<T>(), page, pageSize, 0, 0);
}
