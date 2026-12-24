using PurchaseManagement.Core.Entities;

namespace PurchaseManagement.Core.Interfaces;

public static class DocumentTypes
{
    public const string Quotation = "Quotation";
    public const string PurchaseOrder = "PurchaseOrder";
    public const string GoodsReceipt = "GoodsReceipt";
}

public interface IStatusHistoryRepository
{
    void Add(
        string documentType,
        int documentId,
        string? fromStatus,
        string toStatus,
        int? userId,
        string? reason = null);

    Task<List<DocumentStatusHistory>> GetAsync(string documentType, int documentId);

    /// <summary>Người thực hiện lần chuyển gần nhất sang trạng thái đã cho.</summary>
    Task<int?> GetLastActorAsync(string documentType, int documentId, string toStatus);
}
