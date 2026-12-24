using PurchaseManagement.Core.Entities;

namespace PurchaseManagement.Core.Interfaces
{
    public interface IQuotationRepository : IRepository<Quotation>
    {
        Task ExpireOverdueAsync(DateOnly today);

        Task<(List<Quotation> Items, int TotalCount)> GetFilteredWithDetailsAsync(
            string? status,
            int? supplierId,
            DateTime? fromDate,
            DateTime? toDateExclusive,
            int page,
            int pageSize);

        Task<Quotation?> GetWithDetailsByIdAsync(int id);

        Task<List<Quotation>> GetForCompareAsync(int materialId,DateTime? from,DateTime? to);

        Task<Quotation?> GetWithDetailsByIdForUpdateAsync(int id);
    }
}