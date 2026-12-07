using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Supplier
{
    public class SupplierResponse
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? TaxCode { get; set; }

        public string Country { get; set; } = string.Empty;

        public string Currency { get; set; } = string.Empty;

        public int PaymentTermDays { get; set; }

        public int LeadTimeDays { get; set; }

        public string Status { get; set; } = string.Empty;

        public decimal? Rating { get; set; }

        public string? Notes { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedDate { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public List<SupplierContactResponse> Contacts { get; set; } = new();

        public SupplierKpiResponse? LatestKPI { get; set; }
    }
}
