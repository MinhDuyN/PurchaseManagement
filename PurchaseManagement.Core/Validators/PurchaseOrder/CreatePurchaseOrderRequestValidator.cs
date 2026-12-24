using FluentValidation;
using PurchaseManagement.Shared.DTOs.PurchaseOrder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Validators.PurchaseOrder
{
    public class CreatePurchaseOrderRequestValidator : AbstractValidator<CreatePurchaseOrderRequest>
    {
        public CreatePurchaseOrderRequestValidator()
        {
            RuleFor(x => x.SupplierId)
                .GreaterThan(0)
                .WithMessage("Nhà cung cấp không hợp lệ. / Supplier ID must be greater than 0.")
                .WithErrorCode("PO_SUPPLIER_ID_INVALID");

            RuleFor(x => x.Items)
                .NotNull()
                .WithMessage("Danh sách vật tư không được để trống. / Items are required.")
                .WithErrorCode("PO_ITEMS_NULL")
                .Must(items => items != null && items.Count > 0)
                .WithMessage("Đơn mua hàng phải có ít nhất một vật tư. / Purchase Order must contain at least one item.")
                .WithErrorCode("PO_ITEMS_REQUIRED");

            RuleForEach(x => x.Items)
                .NotNull()
                .WithMessage("Dòng vật tư không được null. / Item cannot be null.")
                .WithErrorCode("PO_ITEM_NULL")
                .SetValidator(new CreatePurchaseOrderItemRequestValidator());

            RuleFor(x => x.ExpectedDeliveryDate)
                .Must((request, expectedDate) =>
                    expectedDate > request.OrderDate)
                .WithMessage("Ngày giao hàng dự kiến phải sau ngày đặt hàng. / Expected delivery date must be after order date.")
                .WithErrorCode("PO_EXPECTED_DELIVERY_DATE_INVALID");

            RuleFor(x => x.OrderDate)
                .Must(orderDate =>
                    orderDate <= DateOnly.FromDateTime(DateTime.Today).AddDays(7))
                .WithMessage("Ngày đặt hàng không được vượt quá 7 ngày trong tương lai. / Order date cannot be more than 7 days in the future.")
                .WithErrorCode("PO_ORDER_DATE_TOO_FAR");

            RuleFor(x => x.Currency)
                .Must(Currencies.IsSupported)
                .WithMessage("Loại tiền tệ phải là VND, USD, EUR hoặc CNY. / Currency must be VND, USD, EUR or CNY.")
                .WithErrorCode("PO_CURRENCY_INVALID");

            RuleFor(x => x.Notes)
                .MaximumLength(1000)
                .WithMessage("Ghi chú không được vượt quá 1000 ký tự. / Notes must not exceed 1000 characters.")
                .WithErrorCode("PO_NOTES_TOO_LONG");

            RuleFor(x => x.ExchangeRate)
                .GreaterThan(0)
                .PrecisionScale(12, 4, true)
                .When(x => !string.Equals(
                    x.Currency,
                    "VND",
                    StringComparison.OrdinalIgnoreCase))
                .WithMessage("Tỷ giá ngoại tệ phải lớn hơn 0, tối đa 8 chữ số phần nguyên và 4 chữ số thập phân. / Exchange rate must be greater than 0 with at most 8 integer digits and 4 decimal places.")
                .WithErrorCode("PO_EXCHANGE_RATE_INVALID");
        }
    }
}
