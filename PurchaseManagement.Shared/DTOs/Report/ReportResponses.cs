using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Report
{
    public class PurchaseSummaryResponse
    {
        public int TotalOrders { get; set; }
        public decimal TotalAmountVnd { get; set; }
        public List<PurchaseOrderStatusSummary> OrdersByStatus { get; set; } = new();
    }

    public class PurchaseOrderStatusSummary
    {
        public string Status { get; set; } = string.Empty;
        public int TotalOrders { get; set; }
    }

    public class SpendingBySupplierResponse
    {
        public int SupplierId { get; set; }
        public string SupplierCode { get; set; } = string.Empty;
        public string SupplierName { get; set; } = string.Empty;
        public int TotalOrders { get; set; }
        public decimal TotalAmountVnd { get; set; }
    }

    public class SpendingByMaterialResponse
    {
        public int MaterialId { get; set; }
        public string MaterialCode { get; set; } = string.Empty;
        public string MaterialName { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal TotalQuantity { get; set; }
        public decimal TotalAmountVnd { get; set; }
    }

    public class SpendingByMonthResponse
    {
        public string YearMonth { get; set; } = string.Empty;
        public int TotalOrders { get; set; }
        public decimal TotalAmountVnd { get; set; }
    }

    public class TopSupplierResponse
    {
        public int SupplierId { get; set; }
        public string SupplierCode { get; set; } = string.Empty;
        public string SupplierName { get; set; } = string.Empty;
        public int TotalOrders { get; set; }
        public decimal TotalAmountVnd { get; set; }
    }

    public class TopMaterialResponse
    {
        public int MaterialId { get; set; }
        public string MaterialCode { get; set; } = string.Empty;
        public string MaterialName { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal TotalQuantity { get; set; }
        public decimal TotalAmountVnd { get; set; }
    }

    public class PoCycleTimeResponse
    {
        public int TotalCompletedOrders { get; set; }
        public decimal AverageCycleTimeDays { get; set; }
    }

    public class LowStockResponse
    {
        public int MaterialId { get; set; }
        public string MaterialCode { get; set; } = string.Empty;
        public string MaterialName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal CurrentStock { get; set; }
        public decimal MinStockQty { get; set; }
        public decimal ShortageQty { get; set; }
    }

    public class PendingDeliveryResponse
    {
        public int PurchaseOrderId { get; set; }
        public string PONumber { get; set; } = string.Empty;
        public int SupplierId { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateOnly OrderDate { get; set; }
        public DateOnly ExpectedDeliveryDate { get; set; }
        public int DaysOverdue { get; set; }
    }
}
