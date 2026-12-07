using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Quotation
{
    public class CreateQuotationRequest
    {
        public int SupplierId { get; set; }

        public DateOnly ValidUntilDate { get; set; }

        public string? Notes { get; set; }

        public List<CreateQuotationItemRequest> Items { get; set; } = new();
    }
}
