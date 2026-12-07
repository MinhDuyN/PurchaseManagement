using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Supplier
{
    public class SupplierFilterRequest
    {
        public string? Keyword { get; set; }

        public string? Country { get; set; }

        public string? Status { get; set; }

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public string? SortBy { get; set; }

        public string SortDirection { get; set; } = "asc";
    }
}
