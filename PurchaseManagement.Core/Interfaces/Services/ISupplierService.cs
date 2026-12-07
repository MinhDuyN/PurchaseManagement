using PurchaseManagement.Shared.DTOs.Supplier;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Interfaces.Services
{
    public interface ISupplierService
    {
        Task<(IEnumerable<SupplierResponse> Items, int TotalCount)> GetAllAsync(SupplierFilterRequest request);
        Task<SupplierResponse?> GetByIdAsync(int id);
        Task<SupplierResponse> CreateAsync(CreateSupplierRequest request);
        Task UpdateAsync(int id, UpdateSupplierRequest request);
        Task DeleteAsync(int id);
        Task<IEnumerable<SupplierMaterialResponse>> GetSupplierMaterialsAsync(int supplierId);
        Task<SupplierMaterialResponse> AddSupplierMaterialAsync(int supplierId,CreateSupplierMaterialRequest request);
        Task DeleteSupplierMaterialAsync(int supplierId,int materialId);
        Task<IEnumerable<SupplierKpiResponse>> GetSupplierKpisAsync(int supplierId);
        Task<(IEnumerable<PurchaseOrderSummaryResponse> Items,int TotalCount,decimal TotalAmount)> GetSupplierPurchaseOrdersAsync(int supplierId,SupplierPurchaseOrderFilterRequest request);
        Task<IEnumerable<SupplierKpiResponse>> GetSupplierKpisByMonthAsync(string yearMonth);
        Task<IEnumerable<SupplierKpiResponse>> GetSupplierKpisByDateRangeAsync(int supplierId,string? from,string? to);
        Task<IEnumerable<SupplierKpiResponse>> CalculateSupplierKpisAsync(string yearMonth);
    }
}
