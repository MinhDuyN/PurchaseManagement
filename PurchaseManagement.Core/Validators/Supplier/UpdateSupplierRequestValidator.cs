using FluentValidation;
using PurchaseManagement.Shared.DTOs.Supplier;

namespace PurchaseManagement.Core.Validators.Supplier;

public class UpdateSupplierRequestValidator : AbstractValidator<UpdateSupplierRequest>
{
    public UpdateSupplierRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Tên nhà cung cấp không được để trống. / Supplier name is required.")
            .WithErrorCode("SUPPLIER_NAME_REQUIRED")
            .MinimumLength(2)
            .WithMessage("Tên nhà cung cấp phải có ít nhất 2 ký tự. / Supplier name must be at least 2 characters.")
            .WithErrorCode("SUPPLIER_NAME_TOO_SHORT")
            .MaximumLength(200)
            .WithMessage("Tên nhà cung cấp không được vượt quá 200 ký tự. / Supplier name must not exceed 200 characters.")
            .WithErrorCode("SUPPLIER_NAME_TOO_LONG");

        RuleFor(x => x.TaxCode)
            .Matches(@"^\d{10}$|^\d{13}$")
            .WithMessage("Mã số thuế phải gồm đúng 10 hoặc 13 chữ số. / Tax code must contain exactly 10 or 13 digits.")
            .WithErrorCode("SUPPLIER_TAX_CODE_INVALID")
            .When(x => !string.IsNullOrWhiteSpace(x.TaxCode));

        RuleFor(x => x.Country)
            .NotEmpty()
            .WithMessage("Quốc gia không được để trống. / Country is required.")
            .WithErrorCode("SUPPLIER_COUNTRY_REQUIRED")
            .MaximumLength(100)
            .WithMessage("Tên quốc gia không được vượt quá 100 ký tự. / Country must not exceed 100 characters.")
            .WithErrorCode("SUPPLIER_COUNTRY_TOO_LONG");

        RuleFor(x => x.Currency)
            .Must(x => x == "VND" || x == "USD" || x == "EUR" || x == "CNY")
            .WithMessage("Loại tiền tệ phải là VND, USD, EUR hoặc CNY. / Currency must be VND, USD, EUR or CNY.")
            .WithErrorCode("SUPPLIER_CURRENCY_INVALID");

        RuleFor(x => x.PaymentTermDays)
            .InclusiveBetween(1, 365)
            .WithMessage("Điều khoản thanh toán phải từ 1 đến 365 ngày. / Payment term must be between 1 and 365 days.")
            .WithErrorCode("SUPPLIER_PAYMENT_TERM_INVALID");

        RuleFor(x => x.LeadTimeDays)
            .InclusiveBetween(1, 365)
            .WithMessage("Thời gian giao hàng phải từ 1 đến 365 ngày. / Lead time must be between 1 and 365 days.")
            .WithErrorCode("SUPPLIER_LEAD_TIME_INVALID");

        RuleFor(x => x.Rating)
            .InclusiveBetween(0, 5)
            .WithMessage("Đánh giá nhà cung cấp phải từ 0 đến 5. / Supplier rating must be between 0 and 5.")
            .WithErrorCode("SUPPLIER_RATING_INVALID")
            .When(x => x.Rating.HasValue);

        RuleFor(x => x.Notes)
            .MaximumLength(500)
            .WithMessage("Ghi chú không được vượt quá 500 ký tự. / Notes must not exceed 500 characters.")
            .WithErrorCode("SUPPLIER_NOTES_TOO_LONG");
    }
}