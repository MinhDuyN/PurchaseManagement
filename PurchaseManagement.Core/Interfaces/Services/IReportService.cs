using PurchaseManagement.Shared.DTOs.Report;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Interfaces.Services
{
    public interface IReportService
    {
        Task<PurchaseSummaryResponse> GetPurchaseSummaryAsync(
            DateOnly from,
            DateOnly to,
            int? supplierId);

        Task<IEnumerable<SpendingBySupplierResponse>> GetSpendingBySupplierAsync(
            DateOnly? from,
            DateOnly? to);

        Task<IEnumerable<SpendingByMaterialResponse>> GetSpendingByMaterialAsync(
            DateOnly? from,
            DateOnly? to);

        Task<IEnumerable<SpendingByMonthResponse>> GetSpendingByMonthAsync(
            int year);

        Task<IEnumerable<TopSupplierResponse>> GetTopSuppliersAsync(
            int limit,
            DateOnly? from,
            DateOnly? to);

        Task<IEnumerable<TopMaterialResponse>> GetTopMaterialsAsync(
            int limit,
            DateOnly? from,
            DateOnly? to);

        Task<PoCycleTimeResponse> GetPoCycleTimeAsync(
            DateOnly from,
            DateOnly to);

        Task<IEnumerable<LowStockResponse>> GetLowStockAsync(
            int? categoryId);

        Task<IEnumerable<PendingDeliveryResponse>> GetPendingDeliveriesAsync();
    }
}
