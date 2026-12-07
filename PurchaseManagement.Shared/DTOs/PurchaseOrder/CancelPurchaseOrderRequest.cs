using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.PurchaseOrder
{
    public class CancelPurchaseOrderRequest
    {
        public string CancelReason { get; set; } = string.Empty;
    }
}
