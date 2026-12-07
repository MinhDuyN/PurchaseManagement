using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Supplier
{
    public class CreateSupplierMaterialRequest
    {
        public int MaterialId { get; set; }

        public decimal? UnitPrice { get; set; }

        public string? Currency { get; set; }

        public int? LeadTimeDays { get; set; }
    }
}
