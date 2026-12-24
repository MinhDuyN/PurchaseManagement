using PurchaseManagement.Shared.DTOs.Common;
using PurchaseManagement.Shared.DTOs.Material;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Interfaces.Services
{
    public interface IMaterialService
    {
        Task<(IEnumerable<MaterialResponse> Items, int TotalCount)> GetAllAsync(MaterialFilterRequest request);

        Task<MaterialResponse> GetByIdAsync(int id);

        Task<MaterialResponse> CreateAsync(CreateMaterialRequest request);

        Task UpdateAsync(int id, UpdateMaterialRequest request);

        Task DeleteAsync(int id);
        Task<PagedResponse<StockTransactionResponse>> GetStockTransactionsAsync(int id, PagedRequest request);

        Task<IEnumerable<MaterialCategoryResponse>> GetCategoriesAsync();
    }
}
