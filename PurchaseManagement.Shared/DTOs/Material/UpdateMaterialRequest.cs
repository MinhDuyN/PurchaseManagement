using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Material
{
    public class UpdateMaterialRequest
    {
        public string Name { get; set; } = string.Empty;

        public int CategoryId { get; set; }

        public string Unit { get; set; } = string.Empty;

        public string? Description { get; set; }

        public decimal MinStockQty { get; set; }
    }
}
