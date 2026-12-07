using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.PurchaseOrder
{
    public class PurchaseOrderDetailResponse
    {
        public int Id { get; set; }

        public string PONumber { get; set; } = string.Empty;

        public int SupplierId { get; set; }

        public string SupplierCode { get; set; } = string.Empty;

        public string SupplierName { get; set; } = string.Empty;

        public int? QuotationId { get; set; }

        public int CreatedByUserId { get; set; }

        public string Status { get; set; } = string.Empty;

        public DateOnly OrderDate { get; set; }

        public DateOnly ExpectedDeliveryDate { get; set; }

        public DateOnly? ActualDeliveryDate { get; set; }

        public string Currency { get; set; } = string.Empty;

        public decimal ExchangeRate { get; set; }

        public decimal TotalAmount { get; set; }

        public decimal TotalAmountVnd { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedDate { get; set; }

        public List<PurchaseOrderItemResponse> Items { get; set; } = new();

        public List<PurchaseOrderGoodsReceiptResponse> GoodsReceipts { get; set; } = new();
    }
}
