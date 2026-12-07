using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Quotation
{
    public class UpdateQuotationStatusRequest
    {
        public string Status { get; set; } = string.Empty;
    }
}
