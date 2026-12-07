using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Supplier
{
    public class CreateSupplierRequest
    {
        public string Name { get; set; } = string.Empty;

        public string? TaxCode { get; set; }

        public string Country { get; set; } = string.Empty;

        public string Currency { get; set; } = string.Empty;

        public int PaymentTermDays { get; set; }

        public int LeadTimeDays { get; set; }

        public decimal? Rating { get; set; }

        public string? Notes { get; set; }
    }
}
