using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Quotation
{
    public class QuotationCompareResponse
    {
        public int MaterialId { get; set; }
        public string MaterialName { get; set; } = string.Empty;

        public List<QuotationCompareItemResponse> Quotations { get; set; } = new();
    }

    public class QuotationCompareItemResponse
    {
        public int SupplierId { get; set; }
        public string SupplierName { get; set; } = string.Empty;

        public decimal? UnitPrice { get; set; }
        public string? Currency { get; set; }
        public decimal? UnitPriceVND { get; set; }

        public int? DeliveryDays { get; set; }
        public bool IsLowest { get; set; }

        public int QuotationId { get; set; }
        public DateOnly? ValidUntilDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
