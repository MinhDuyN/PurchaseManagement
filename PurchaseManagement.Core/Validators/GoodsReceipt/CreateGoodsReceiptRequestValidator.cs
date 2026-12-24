using FluentValidation;
using PurchaseManagement.Shared.DTOs.GoodsReceipt;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Validators.GoodsReceipt
{
    public class CreateGoodsReceiptRequestValidator: AbstractValidator<CreateGoodsReceiptRequest>
    {
        public CreateGoodsReceiptRequestValidator()
        {
            RuleFor(x => x.PurchaseOrderId)
                .GreaterThan(0)
                .WithMessage("Đơn mua hàng không hợp lệ. / Purchase Order ID must be greater than 0.")
                .WithErrorCode("GRN_PURCHASE_ORDER_ID_INVALID");

            RuleFor(x => x.ReceiptDate)
                .Must(date => date != default)
                .WithMessage("Ngày nhận hàng không được để trống. / Receipt date is required.")
                .WithErrorCode("GRN_RECEIPT_DATE_REQUIRED");

            RuleFor(x => x.DeliveryNote)
                .MaximumLength(100)
                .WithMessage("Số phiếu giao hàng không được vượt quá 100 ký tự. / Delivery note must not exceed 100 characters.")
                .WithErrorCode("GRN_DELIVERY_NOTE_TOO_LONG");

            RuleFor(x => x.Notes)
                .MaximumLength(500)
                .WithMessage("Ghi chú không được vượt quá 500 ký tự. / Notes must not exceed 500 characters.")
                .WithErrorCode("GRN_NOTES_TOO_LONG");

            RuleFor(x => x.Items)
                .NotNull()
                .WithMessage("Danh sách vật tư nhận không được null. / Received items cannot be null.")
                .WithErrorCode("GRN_ITEMS_NULL")
                .Must(items => items != null && items.Count > 0)
                .WithMessage("Phiếu nhận hàng phải có ít nhất một vật tư. / Goods Receipt must contain at least one item.")
                .WithErrorCode("GRN_ITEMS_REQUIRED");

            RuleForEach(x => x.Items)
                .NotNull()
                .WithMessage("Dòng vật tư không được null. / Item cannot be null.")
                .WithErrorCode("GRN_ITEM_NULL")
                .SetValidator(new CreateGoodsReceiptItemRequestValidator());
        }
    }
}
