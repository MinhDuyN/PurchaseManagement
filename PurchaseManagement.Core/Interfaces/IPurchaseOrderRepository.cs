using PurchaseManagement.Core.Entities;
using PurchaseManagement.Shared.DTOs.PurchaseOrder;
namespace PurchaseManagement.Core.Interfaces;

public interface IPurchaseOrderRepository : IRepository<PurchaseOrder>
{
    Task<string?> GetLastPONumberAsync(string prefix);

    //Task<List<PurchaseOrder>> GetFilteredWithDetailsAsync(
    //    List<string>? statuses,
    //    int? supplierId,
    //    DateOnly? fromDate,
    //    DateOnly? toDateExclusive);

    Task<List<PurchaseOrderListResponse>> GetFilteredListAsync(
    List<string>? statuses,
    int? supplierId,
    DateOnly? fromDate,
    DateOnly? toDateExclusive);

    Task<PurchaseOrder?> GetWithDetailsByIdAsync(int id);

    Task<PurchaseOrder?> GetTrackedWithDetailsByIdAsync(int id);
}