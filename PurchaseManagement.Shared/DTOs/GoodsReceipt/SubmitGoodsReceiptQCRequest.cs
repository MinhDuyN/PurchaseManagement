using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Shared.DTOs.GoodsReceipt
{
    public class SubmitGoodsReceiptQCRequest
    {
        public List<SubmitGoodsReceiptQCItemRequest> Items { get; set; } = new();

        public bool? AcceptConditionalPass { get; set; }
    }
}
