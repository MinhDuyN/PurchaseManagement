using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Material
{
    public class MaterialFilterRequest
    {
        public string? Keyword { get; set; }

        public int? CategoryId { get; set; }

        public bool? LowStock { get; set; }

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public string SortBy { get; set; } = "Code";

        public string SortDirection { get; set; } = "asc";
    }
}
