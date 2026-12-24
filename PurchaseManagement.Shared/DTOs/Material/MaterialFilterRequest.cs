using PurchaseManagement.Shared.DTOs.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Material
{
    public class MaterialFilterRequest : PagedRequest
    {
        public string? Keyword { get; set; }

        public int? CategoryId { get; set; }

        public bool? LowStock { get; set; }

        public string SortBy { get; set; } = "Code";

        public string SortDirection { get; set; } = "asc";
    }
}
