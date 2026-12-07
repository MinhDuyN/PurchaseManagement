using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.PurchaseOrder
{
    public class PurchaseOrderListResponse
    {
        public int Id { get; set; }

        public string PONumber { get; set; } = string.Empty;

        public int SupplierId { get; set; }

        public string SupplierCode { get; set; } = string.Empty;

        public string SupplierName { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public DateOnly OrderDate { get; set; }

        public DateOnly ExpectedDeliveryDate { get; set; }

        public string Currency { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }

        public decimal TotalAmountVnd { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}
