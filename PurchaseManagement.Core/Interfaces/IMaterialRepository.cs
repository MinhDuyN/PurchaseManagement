using PurchaseManagement.Core.Entities;

namespace PurchaseManagement.Core.Interfaces;

public interface IMaterialRepository: IRepository<Material>
{
    Task<(IEnumerable<Material> Items, int TotalCount)>GetFilteredAsync(string? keyword,int? categoryId,bool? lowStock,int page,int pageSize,string sortBy,string sortDirection);

    Task<Material?> GetDetailByIdAsync(int id);

    Task<MaterialCategory?> GetCategoryByIdAsync(int categoryId);

    Task<IEnumerable<MaterialCategory>> GetCategoriesAsync();

    Task<bool> HasActivePurchaseOrderItemsAsync(int materialId);

    Task<string?> GetLastCodeByCategoryAsync(string categoryCode);
}