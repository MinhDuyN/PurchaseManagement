using PurchaseManagement.Core.Entities;

namespace PurchaseManagement.Core.Interfaces
{
    public interface IQuotationRepository : IRepository<Quotation>
    {
        Task<string?> GetLastQuotationNumberAsync(string prefix);
        Task<List<Quotation>> GetFilteredWithDetailsAsync(
            string? status,
            int? supplierId,
            DateTime? fromDate,
            DateTime? toDateExclusive);

        Task<Quotation?> GetWithDetailsByIdAsync(int id);

        Task<List<Quotation>> GetForCompareAsync(int materialId,DateTime? from,DateTime? to);

        Task<Quotation?> GetWithDetailsByIdForUpdateAsync(int id);
    }
}