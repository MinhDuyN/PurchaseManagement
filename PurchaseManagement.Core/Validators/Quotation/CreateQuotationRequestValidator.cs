using FluentValidation;
using PurchaseManagement.Shared.DTOs.Quotation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Validators.Quotation
{
    public class CreateQuotationRequestValidator: AbstractValidator<CreateQuotationRequest>
    {
        public CreateQuotationRequestValidator()
        {
            RuleFor(x => x.SupplierId)
                .GreaterThan(0)
                .WithMessage("Nhà cung cấp không hợp lệ. / Supplier is invalid.")
                .WithErrorCode("QUOTATION_SUPPLIER_ID_INVALID");

            RuleFor(x => x.ValidUntilDate)
                .GreaterThan(DateOnly.FromDateTime(DateTime.Today))
                .WithMessage("Ngày hết hạn báo giá phải lớn hơn ngày hiện tại. / Quotation expiry date must be after today.")
                .WithErrorCode("QUOTATION_VALID_UNTIL_INVALID");

            RuleFor(x => x.Items)
                .NotEmpty()
                .WithMessage("Báo giá phải có ít nhất một vật tư. / Quotation must contain at least one item.")
                .WithErrorCode("QUOTATION_ITEMS_REQUIRED");

            RuleForEach(x => x.Items)
                .NotNull()
                .WithMessage("Dòng vật tư không được null. / Item cannot be null.")
                .WithErrorCode("QUOTATION_ITEM_NULL")
                .SetValidator(new CreateQuotationItemRequestValidator());

            RuleFor(x => x.Notes)
                .MaximumLength(500)
                .WithMessage("Ghi chú không được vượt quá 500 ký tự. / Notes must not exceed 500 characters.")
                .WithErrorCode("QUOTATION_NOTES_TOO_LONG");
        }
    }
}
