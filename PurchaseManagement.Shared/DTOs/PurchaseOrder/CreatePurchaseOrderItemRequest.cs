using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.PurchaseOrder
{
    public class CreatePurchaseOrderItemRequest
    {
        public int MaterialId { get; set; }

        public decimal Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public string? Notes { get; set; }
    }
}
