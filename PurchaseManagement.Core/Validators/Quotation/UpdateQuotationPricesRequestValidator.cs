using FluentValidation;
using PurchaseManagement.Shared.DTOs.Quotation;

namespace PurchaseManagement.Core.Validators.Quotation
{
    public class UpdateQuotationPricesRequestValidator : AbstractValidator<UpdateQuotationPricesRequest>
    {
        public UpdateQuotationPricesRequestValidator()
        {
            RuleFor(x => x.Items)
                .NotEmpty()
                .WithMessage("Cần ít nhất một dòng giá. / At least one price line is required.")
                .WithErrorCode("QUOTATION_PRICES_REQUIRED");

            RuleForEach(x => x.Items)
                .NotNull()
                .WithMessage("Dòng giá không được null. / Price line cannot be null.")
                .WithErrorCode("QUOTATION_PRICE_ITEM_NULL")
                .ChildRules(item =>
                {
                    item.RuleFor(x => x.UnitPrice)
                        .InclusiveBetween(0, 999999999999m)
                        .PrecisionScale(18, 4, true)
                        .WithMessage("Đơn giá phải không âm và có tối đa 4 chữ số thập phân. / Unit price must be non-negative with at most 4 decimal places.")
                        .WithErrorCode("QUOTATION_ITEM_UNIT_PRICE_INVALID");

                    item.RuleFor(x => x.Currency)
                        .Must(Currencies.IsSupported)
                        .WithMessage("Loại tiền tệ phải là VND, USD, EUR hoặc CNY. / Currency must be VND, USD, EUR or CNY.")
                        .WithErrorCode("QUOTATION_ITEM_CURRENCY_INVALID");

                    item.RuleFor(x => x.DeliveryDays)
                        .InclusiveBetween(1, 3650)
                        .WithMessage("Số ngày giao hàng phải từ 1 đến 3650. / Delivery days must be between 1 and 3650.")
                        .WithErrorCode("QUOTATION_ITEM_DELIVERY_DAYS_INVALID");
                });
        }
    }
}
