using PurchaseManagement.Shared.DTOs.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Supplier
{
    public class SupplierPurchaseOrderFilterRequest : PagedRequest
    {

        public string? Status { get; set; }
    }
}
