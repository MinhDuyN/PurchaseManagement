using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.PurchaseOrder
{
    public class UpdatePurchaseOrderStatusRequest
    {
        public string NewStatus { get; set; } = string.Empty;

        public string? ReturnReason { get; set; }

        /// <summary>Bắt buộc khi đóng PO chưa nhận đủ hàng.</summary>
        public string? CloseReason { get; set; }
    }
}
