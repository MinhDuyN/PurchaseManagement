using FluentValidation;
using PurchaseManagement.Shared.DTOs.Quotation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Validators.Quotation
{
    public class CreateQuotationItemRequestValidator: AbstractValidator<CreateQuotationItemRequest>
    {
        public CreateQuotationItemRequestValidator()
        {
            RuleFor(x => x.MaterialId)
                .GreaterThan(0)
                .WithMessage("Mã vật tư không hợp lệ. / Material ID must be greater than 0.")
                .WithErrorCode("QUOTATION_ITEM_MATERIAL_ID_INVALID");

            RuleFor(x => x.RequestedQty)
                .GreaterThan(0)
                .WithMessage("Số lượng yêu cầu phải lớn hơn 0. / Requested quantity must be greater than 0.")
                .WithErrorCode("QUOTATION_ITEM_REQUESTED_QTY_INVALID");

            RuleFor(x => x.UnitPrice)
                .GreaterThanOrEqualTo(0)
                .When(x => x.UnitPrice.HasValue)
                .WithMessage("Đơn giá không được âm. / Unit price must be greater than or equal to 0.")
                .WithErrorCode("QUOTATION_ITEM_UNIT_PRICE_INVALID");

            RuleFor(x => x.Currency)
                .Must(x =>
                    x == "VND" ||
                    x == "USD" ||
                    x == "EUR" ||
                    x == "CNY")
                .WithMessage("Loại tiền tệ không hợp lệ. / Currency must be VND, USD, EUR or CNY.")
                .WithErrorCode("QUOTATION_ITEM_CURRENCY_INVALID");

            RuleFor(x => x.DeliveryDays)
                .GreaterThanOrEqualTo(0)
                .When(x => x.DeliveryDays.HasValue)
                .WithMessage("Số ngày giao hàng không được âm. / Delivery days must be greater than or equal to 0.")
                .WithErrorCode("QUOTATION_ITEM_DELIVERY_DAYS_INVALID");

            RuleFor(x => x.Notes)
                .MaximumLength(300)
                .WithMessage("Ghi chú không được vượt quá 300 ký tự. / Notes must not exceed 300 characters.")
                .WithErrorCode("QUOTATION_ITEM_NOTES_TOO_LONG");
        }
    }
}
