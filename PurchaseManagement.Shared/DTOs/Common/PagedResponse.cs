namespace PurchaseManagement.Shared.DTOs.Common;

public class PagedResponse<T>
{
    public PagedResponse(IEnumerable<T> items, int totalCount, PagedRequest request)
    {
        Items = items.ToList();
        TotalCount = totalCount;
        Page = request.Page;
        PageSize = request.PageSize;
        TotalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize);
    }

    public List<T> Items { get; }

    public int TotalCount { get; }

    public int Page { get; }

    public int PageSize { get; }

    public int TotalPages { get; }
}
