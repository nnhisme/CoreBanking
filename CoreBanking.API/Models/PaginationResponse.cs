namespace CoreBanking.API.Models;

public class PaginationResponse<T>(int pageIndex, int pageSize, int totalCount, IEnumerable<T> items)
{
    public int PageIndex { get; } = pageIndex;
    public int PageSize { get; } = pageSize;
    public int TotalCount { get; } = totalCount;
    public IEnumerable<T> Items { get; } = items;
}