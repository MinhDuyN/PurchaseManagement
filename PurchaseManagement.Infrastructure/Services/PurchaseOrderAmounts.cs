using PurchaseManagement.Shared.Exceptions;

namespace PurchaseManagement.Infrastructure.Services;

/// <summary>
/// Quy tắc tiền: làm tròn từng dòng về 2 chữ số thập phân rồi mới cộng, để tổng đầu phiếu
/// luôn bằng tổng các dòng (cột TotalPrice trong DB cũng làm tròn như vậy).
/// Tiền VND = tổng đã làm tròn × tỷ giá.
/// </summary>
public static class PurchaseOrderAmounts
{
    // Giới hạn của DECIMAL(18,2).
    private const decimal MaxAmount = 9_999_999_999_999_999.99m;

    public static (decimal Total, decimal TotalVnd) Calculate(
        IEnumerable<(decimal Quantity, decimal UnitPrice)> lines,
        decimal exchangeRate)
    {
        var total = 0m;

        foreach (var (quantity, unitPrice) in lines)
        {
            total += Round(quantity * unitPrice);

            if (total > MaxAmount || total * exchangeRate > MaxAmount)
            {
                throw new BusinessRuleException(
                    "Purchase Order total amount is too large.",
                    "PO_TOTAL_TOO_LARGE");
            }
        }

        return (total, Round(total * exchangeRate));
    }

    private static decimal Round(decimal value)
    {
        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
