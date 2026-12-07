using PurchaseManagement.Core.Entities;

namespace PurchaseManagement.Core.Interfaces;

public interface ISupplierRepository
    : IRepository<Supplier>
{
    Task<Supplier?> GetByTaxCodeAsync(string taxCode);
    Task<bool> HasActivePurchaseOrdersAsync(int supplierId);
    Task<Supplier?> GetDetailByIdAsync(int id);
    Task<(IEnumerable<Supplier> Items, int TotalCount)> GetFilteredAsync(string? keyword,string? country,string? status,int page,int pageSize,string? sortBy,string sortDirection);
    Task<string?> GetLastSupplierCodeAsync(string prefix);
    Task<IEnumerable<SupplierMaterial>> GetSupplierMaterialsAsync(int supplierId);
    Task<bool> SupplierMaterialExistsAsync(int supplierId, int materialId);
    Task AddSupplierMaterialAsync(SupplierMaterial supplierMaterial);
    Task<bool> IsSupplierMaterialInUseAsync(int supplierId,int materialId);
    void DeleteSupplierMaterial(SupplierMaterial supplierMaterial);
    Task<IEnumerable<SupplierKpi>> GetSupplierKpisAsync(int supplierId);
    Task<(IEnumerable<PurchaseOrder> Items,int TotalCount,decimal TotalAmount)> GetSupplierPurchaseOrdersAsync(int supplierId,int page,int pageSize,string? status);
    Task<IEnumerable<SupplierKpi>> GetSupplierKpisByMonthAsync(string yearMonth);
    Task<IEnumerable<SupplierKpi>> GetSupplierKpisByDateRangeAsync(int supplierId,string? from,string? to);
    Task<IEnumerable<SupplierKpi>> CalculateSupplierKpisAsync(string yearMonth);

}