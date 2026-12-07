using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.PurchaseOrder
{
    public class DeliveryStatusItemResponse
    {
        public int MaterialId { get; set; }

        public string MaterialName { get; set; } = string.Empty;

        public decimal OrderedQty { get; set; }

        public decimal ReceivedQty { get; set; }

        public decimal RejectedQty { get; set; }

        public decimal RemainingQty { get; set; }

        public decimal ProgressPct { get; set; }
    }
}
