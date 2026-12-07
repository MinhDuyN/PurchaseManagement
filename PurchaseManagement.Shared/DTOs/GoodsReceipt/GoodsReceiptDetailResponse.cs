using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.GoodsReceipt
{
    public class GoodsReceiptDetailResponse
    {
        public int Id { get; set; }

        public string GRNNumber { get; set; } = string.Empty;

        public int PurchaseOrderId { get; set; }

        public string PONumber { get; set; } = string.Empty;

        public int SupplierId { get; set; }

        public string SupplierName { get; set; } = string.Empty;

        public int ReceivedByUserId { get; set; }

        public string ReceivedByName { get; set; } = string.Empty;

        public DateOnly ReceiptDate { get; set; }

        public string Status { get; set; } = string.Empty;

        public bool? IsOnTime { get; set; }

        public string? DeliveryNote { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedDate { get; set; }

        public List<GoodsReceiptItemResponse> Items { get; set; } = new();
    }
}
