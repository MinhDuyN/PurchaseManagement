using PurchaseManagement.Core.Entities;

namespace PurchaseManagement.Core.Interfaces;

public static class StockTransactionTypes
{
    public const string Opening = "Opening";
    public const string Receipt = "Receipt";
    public const string ReceiptReversal = "ReceiptReversal";
}

public interface IStockTransactionRepository
{
    void Add(StockTransaction transaction);

    Task<(List<StockTransaction> Items, int TotalCount)> GetByMaterialAsync(
        int materialId, int page, int pageSize);
}
