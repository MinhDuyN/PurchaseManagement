using PurchaseManagement.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Interfaces
{
    public interface IGoodsReceiptRepository : IRepository<GoodsReceipt>
    {
        Task<(List<GoodsReceipt> Items, int TotalCount)> GetFilteredListAsync(
            int? purchaseOrderId,
            string? status,
            DateOnly? fromDate,
            DateOnly? toDateExclusive,
            int page,
            int pageSize);

        Task<GoodsReceipt?> GetWithDetailsByIdAsync(int id);
        Task<GoodsReceipt?> GetForQCUpdateByIdAsync(int id);
        Task<GoodsReceipt?> GetForStockUpdateByIdAsync(int id);
        Task<List<GoodsReceipt>> GetPendingQCAsync();
        Task<decimal> GetOutstandingReceivedQtyAsync(int purchaseOrderItemId);
    }
}
