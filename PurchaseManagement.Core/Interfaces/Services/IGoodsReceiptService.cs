using PurchaseManagement.Shared.DTOs.GoodsReceipt;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Interfaces.Services
{
    public interface IGoodsReceiptService
    {
        Task<int> CreateAsync(CreateGoodsReceiptRequest request);

        Task<List<GoodsReceiptListResponse>> GetAllAsync(GoodsReceiptFilterRequest request);

        Task<GoodsReceiptDetailResponse> GetByIdAsync(int id);

        Task<List<GoodsReceiptListResponse>> GetPendingQCAsync();

        Task SubmitQCAsync(int id, SubmitGoodsReceiptQCRequest request);

        Task UpdateStockAsync(int id);
    }
}
