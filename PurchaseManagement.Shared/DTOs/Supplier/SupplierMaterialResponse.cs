using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Supplier
{
    public class SupplierMaterialResponse
    {
        public int MaterialId { get; set; }

        public string MaterialCode { get; set; } = string.Empty;

        public string MaterialName { get; set; } = string.Empty;

        public string Unit { get; set; } = string.Empty;

        public decimal? UnitPrice { get; set; }

        public string? Currency { get; set; }

        public int? LeadTimeDays { get; set; }
    }
}
