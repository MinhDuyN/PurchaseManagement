using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.GoodsReceipt
{
    public class GoodsReceiptQCResultResponse
    {
        public int Id { get; set; }

        public int InspectedByUserId { get; set; }

        public DateOnly InspectedDate { get; set; }

        public decimal SampleQty { get; set; }

        public decimal PassedQty { get; set; }

        public decimal FailedQty { get; set; }

        public decimal AcceptedQty { get; set; }

        public string? FailureReason { get; set; }

        public string Result { get; set; } = string.Empty;

        public string? Notes { get; set; }
    }
}
