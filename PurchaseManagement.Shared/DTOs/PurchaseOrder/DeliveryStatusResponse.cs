using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.PurchaseOrder
{
    public class DeliveryStatusResponse
    {
        public int PoId { get; set; }

        public string PoStatus { get; set; } = string.Empty;

        public List<DeliveryStatusItemResponse> Items { get; set; } = new();

        public decimal OverallProgressPct { get; set; }

        public bool IsOverdue { get; set; }
    }
}
