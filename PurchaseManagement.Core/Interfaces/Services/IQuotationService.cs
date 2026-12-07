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
        Task<List<QuotationResponse>> GetAllAsync(QuotationFilterRequest filter);

        Task<QuotationResponse> GetByIdAsync(int id);
        Task<QuotationResponse> CreateAsync(CreateQuotationRequest request);
        Task<QuotationResponse> UpdateStatusAsync(int id,UpdateQuotationStatusRequest request);
        Task<int> ConvertToPurchaseOrderAsync(int id);
        Task<QuotationCompareResponse> CompareAsync(int materialId,DateTime? from,DateTime? to);
    }
}
