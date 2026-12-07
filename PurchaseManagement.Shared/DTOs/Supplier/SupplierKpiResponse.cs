using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.Supplier
{
    public class SupplierKpiResponse
    {
        public int SupplierId { get; set; }

        public string SupplierCode { get; set; } = string.Empty;

        public string SupplierName { get; set; } = string.Empty;

        public string YearMonth { get; set; } = string.Empty;

        public int TotalOrders { get; set; }

        public int OnTimeDeliveries { get; set; }

        public decimal OnTimeRate { get; set; }

        public decimal QcpassRate { get; set; }

        public decimal? QuantityAccuracy { get; set; }

        public decimal AvgLeadTimeDays { get; set; }

        public decimal Score { get; set; }

        public string WarningLevel { get; set; } = "none";

        public bool SuggestBlacklist { get; set; }

        public bool HasData { get; set; }

        public DateTime CalculatedDate { get; set; }
    }
}
