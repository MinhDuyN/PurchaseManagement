using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.GoodsReceipt
{
    public class CreateGoodsReceiptItemRequest
    {
        public int PurchaseOrderItemId { get; set; }

        public decimal ReceivedQty { get; set; }

        public string? Notes { get; set; }
    }
}
