using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.GoodsReceipt
{
    public class GoodsReceiptItemResponse
    {
        public int Id { get; set; }

        public int PurchaseOrderItemId { get; set; }

        public int MaterialId { get; set; }

        public string MaterialCode { get; set; } = string.Empty;

        public string MaterialName { get; set; } = string.Empty;

        public string Unit { get; set; } = string.Empty;

        public decimal ReceivedQty { get; set; }

        public string? Notes { get; set; }

        public GoodsReceiptQCResultResponse? QCResult { get; set; }
    }
}
