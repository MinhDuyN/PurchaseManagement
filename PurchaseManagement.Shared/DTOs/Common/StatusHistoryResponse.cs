namespace PurchaseManagement.Shared.DTOs.Common;

public class StatusHistoryResponse
{
    public string? FromStatus { get; set; }

    public string ToStatus { get; set; } = string.Empty;

    public string? Reason { get; set; }

    /// <summary>Null khi hệ thống tự chuyển trạng thái (ví dụ báo giá hết hạn).</summary>
    public int? ChangedByUserId { get; set; }

    public string? ChangedByName { get; set; }

    public DateTime ChangedDate { get; set; }
}
