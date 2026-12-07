using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Supplier
{
    public class PurchaseOrderSummaryResponse
    {
        public string PONumber { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public decimal TotalAmountVND { get; set; }

        public DateOnly OrderDate { get; set; }
    }
}
