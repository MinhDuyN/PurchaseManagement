namespace PurchaseManagement.Shared.DTOs.Common;

public class PagedRequest
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = DefaultPageSize;

    /// <summary>Đưa giá trị ngoài phạm vi về giá trị hợp lệ thay vì để SQL báo lỗi.</summary>
    public void Normalize()
    {
        Page = Math.Clamp(Page, 1, int.MaxValue / MaxPageSize);
        PageSize = PageSize < 1 ? DefaultPageSize : Math.Min(PageSize, MaxPageSize);
    }
}
