using PurchaseManagement.Shared.DTOs.Common;
using PurchaseManagement.Shared.DTOs.Quotation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Interfaces.Services
{
    public interface IQuotationService
    {
        Task<PagedResponse<QuotationResponse>> GetAllAsync(QuotationFilterRequest filter);

        Task<QuotationResponse> GetByIdAsync(int id);
        Task<QuotationResponse> CreateAsync(CreateQuotationRequest request);
        Task<QuotationResponse> UpdateStatusAsync(int id,UpdateQuotationStatusRequest request);
        Task<QuotationResponse> UpdatePricesAsync(int id, UpdateQuotationPricesRequest request);
        Task<List<StatusHistoryResponse>> GetHistoryAsync(int id);
        Task<int> ConvertToPurchaseOrderAsync(int id);
        Task<QuotationCompareResponse> CompareAsync(int materialId,DateTime? from,DateTime? to);
    }
}
