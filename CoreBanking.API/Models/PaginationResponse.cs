namespace CoreBanking.API.Models;

public class PaginationResponse<T>(int index, int pageSize, int totalCount, IEnumerable<T> items)
{
    public int Index { get; } = index;
    public int PageSize { get; } = pageSize;
    public int TotalCount { get; } = totalCount;
    public IEnumerable<T> Items { get; } = items;
}