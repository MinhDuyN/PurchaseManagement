using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Quotation
{
    public class CreateQuotationItemRequest
    {
        public int MaterialId { get; set; }

        public decimal RequestedQty { get; set; }

        public decimal? UnitPrice { get; set; }

        public string Currency { get; set; } = "VND";

        public int? DeliveryDays { get; set; }

        public string? Notes { get; set; }
    }
}
