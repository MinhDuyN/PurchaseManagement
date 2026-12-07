using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Quotation
{
    public class QuotationItemResponse
    {
        public int Id { get; set; }

        public int MaterialId { get; set; }

        public string MaterialCode { get; set; } = string.Empty;

        public string MaterialName { get; set; } = string.Empty;

        public string MaterialUnit { get; set; } = string.Empty;

        public decimal RequestedQty { get; set; }

        public decimal? UnitPrice { get; set; }

        public string Currency { get; set; } = string.Empty;

        public int? DeliveryDays { get; set; }

        public string? Notes { get; set; }
    }
}
