using PurchaseManagement.Core.Entities;
using PurchaseManagement.Shared.DTOs.PurchaseOrder;
namespace PurchaseManagement.Core.Interfaces;

public interface IPurchaseOrderRepository : IRepository<PurchaseOrder>
{
    Task<(List<PurchaseOrderListResponse> Items, int TotalCount)> GetFilteredListAsync(
        List<string>? statuses,
        int? supplierId,
        DateOnly? fromDate,
        DateOnly? toDateExclusive,
        int page,
        int pageSize);

    Task<List<PurchaseOrderListResponse>> GetPendingApprovalAsync();

    void ReplaceItems(PurchaseOrder purchaseOrder, IEnumerable<PurchaseOrderItem> items);

    Task<PurchaseOrder?> GetWithDetailsByIdAsync(int id);

    Task<PurchaseOrder?> GetTrackedWithDetailsByIdAsync(int id);
}