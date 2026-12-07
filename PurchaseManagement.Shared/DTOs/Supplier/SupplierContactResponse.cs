using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Supplier
{
    public class SupplierContactResponse
    {
        public int Id { get; set; }

        public string ContactName { get; set; } = string.Empty;

        public string? Position { get; set; }

        public string? Email { get; set; }

        public string? Phone { get; set; }

        public bool IsPrimary { get; set; }
    }
}
