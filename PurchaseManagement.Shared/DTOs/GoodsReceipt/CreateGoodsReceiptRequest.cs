using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.GoodsReceipt
{
    public class CreateGoodsReceiptRequest
    {
        public int PurchaseOrderId { get; set; }

        public DateOnly ReceiptDate { get; set; }

        public string? DeliveryNote { get; set; }

        public string? Notes { get; set; }

        public List<CreateGoodsReceiptItemRequest> Items { get; set; } = new();
    }
}
