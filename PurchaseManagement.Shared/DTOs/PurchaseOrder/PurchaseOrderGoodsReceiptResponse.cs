using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.PurchaseOrder
{
    public class PurchaseOrderGoodsReceiptResponse
    {
        public int Id { get; set; }

        public string GRNNumber { get; set; } = string.Empty;

        public DateOnly ReceiptDate { get; set; }

        public string Status { get; set; } = string.Empty;

        public string? DeliveryNote { get; set; }

        public bool? IsOnTime { get; set; }

        public string? Notes { get; set; }
    }
}
