namespace PurchaseManagement.Shared.DTOs.Material;

public class StockTransactionResponse
{
    public int Id { get; set; }

    public string TransactionType { get; set; } = string.Empty;

    /// <summary>Dương là nhập, âm là đảo phiếu.</summary>
    public decimal Quantity { get; set; }

    public decimal BalanceAfter { get; set; }

    public int? GoodsReceiptId { get; set; }

    public string? GRNNumber { get; set; }

    public string? CreatedByName { get; set; }

    public DateTime CreatedDate { get; set; }

    public string? Notes { get; set; }
}
