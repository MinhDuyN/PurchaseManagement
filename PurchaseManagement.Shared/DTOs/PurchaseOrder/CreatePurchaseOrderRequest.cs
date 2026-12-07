using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.PurchaseOrder
{
    public class CreatePurchaseOrderRequest
    {
        public int SupplierId { get; set; }

        public DateOnly OrderDate { get; set; }

        public DateOnly ExpectedDeliveryDate { get; set; }

        public string Currency { get; set; } = string.Empty;

        public decimal ExchangeRate { get; set; }

        public string? Notes { get; set; }

        public List<CreatePurchaseOrderItemRequest> Items { get; set; } = new();
    }
}
