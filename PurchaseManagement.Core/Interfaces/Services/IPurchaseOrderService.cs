using PurchaseManagement.Shared.DTOs.Common;
using PurchaseManagement.Shared.DTOs.PurchaseOrder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Interfaces.Services
{
    public interface IPurchaseOrderService
    {
        Task<int> CreateAsync(CreatePurchaseOrderRequest request);
        Task UpdateAsync(int id, UpdatePurchaseOrderRequest request);
        Task<List<StatusHistoryResponse>> GetHistoryAsync(int id);
        Task<PagedResponse<PurchaseOrderListResponse>> GetAllAsync(PurchaseOrderFilterRequest request);
        Task<PurchaseOrderDetailResponse?> GetByIdAsync(int id);
        Task<DeliveryStatusResponse> GetDeliveryStatusAsync(int id);
        Task UpdateStatusAsync(int id,UpdatePurchaseOrderStatusRequest request);
        Task CancelAsync(int id,CancelPurchaseOrderRequest request);
        Task<List<PurchaseOrderListResponse>> GetPendingApprovalAsync();
    }
}
