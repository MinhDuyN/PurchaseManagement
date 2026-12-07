using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Quotation
{
    public class QuotationResponse
    {
        public int Id { get; set; }

        public string QuotationNumber { get; set; } = string.Empty;

        public int SupplierId { get; set; }

        public string SupplierCode { get; set; } = string.Empty;

        public string SupplierName { get; set; } = string.Empty;

        public int CreatedByUserId { get; set; }

        public string Status { get; set; } = string.Empty;

        public DateOnly ValidUntilDate { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedDate { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public List<QuotationItemResponse> Items { get; set; } = new();
    }
}
