using FluentValidation;
using PurchaseManagement.Shared.DTOs.GoodsReceipt;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Validators.GoodsReceipt
{
    public class CreateGoodsReceiptItemRequestValidator: AbstractValidator<CreateGoodsReceiptItemRequest>
    {
        public CreateGoodsReceiptItemRequestValidator()
        {
            RuleFor(x => x.PurchaseOrderItemId)
                .GreaterThan(0)
                .WithMessage("Chi tiết đơn mua hàng không hợp lệ. / Purchase Order Item ID must be greater than 0.")
                .WithErrorCode("GRN_ITEM_PO_ITEM_ID_INVALID");

            RuleFor(x => x.ReceivedQty)
                .GreaterThan(0)
                .WithMessage("Số lượng nhận phải lớn hơn 0. / Received quantity must be greater than 0.")
                .WithErrorCode("GRN_ITEM_RECEIVED_QTY_INVALID");

            RuleFor(x => x.Notes)
                .MaximumLength(300)
                .WithMessage("Ghi chú không được vượt quá 300 ký tự. / Notes must not exceed 300 characters.")
                .WithErrorCode("GRN_ITEM_NOTES_TOO_LONG");

            RuleFor(x => x.ReceivedQty)
                .PrecisionScale(12, 2, true)
                .WithMessage("Số lượng chỉ được có tối đa 2 chữ số thập phân. / Quantity allows at most 2 decimal places.")
                .WithErrorCode("GRN_ITEM_QTY_SCALE_INVALID");
        }
    }
}
