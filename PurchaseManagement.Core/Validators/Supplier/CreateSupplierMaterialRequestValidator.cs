using FluentValidation;
using PurchaseManagement.Shared.DTOs.Supplier;

namespace PurchaseManagement.Core.Validators.Supplier;

public class CreateSupplierMaterialRequestValidator : AbstractValidator<CreateSupplierMaterialRequest>
{
    public CreateSupplierMaterialRequestValidator()
    {
        RuleFor(x => x.UnitPrice)
            .GreaterThanOrEqualTo(0)
            .PrecisionScale(18, 4, true)
            .WithMessage("Đơn giá phải không âm và có tối đa 4 chữ số thập phân. / Unit price must be non-negative with at most 4 decimal places.")
            .WithErrorCode("SUPPLIER_MATERIAL_PRICE_INVALID");

        RuleFor(x => x.Currency)
            .Must(Currencies.IsSupported)
            .When(x => x.Currency is not null)
            .WithMessage("Loại tiền tệ phải là VND, USD, EUR hoặc CNY. / Currency must be VND, USD, EUR or CNY.")
            .WithErrorCode("SUPPLIER_MATERIAL_CURRENCY_INVALID");

        RuleFor(x => x.LeadTimeDays)
            .InclusiveBetween(1, 365)
            .WithMessage("Thời gian giao hàng phải từ 1 đến 365 ngày. / Lead time must be between 1 and 365 days.")
            .WithErrorCode("SUPPLIER_MATERIAL_LEAD_TIME_INVALID");
    }
}
