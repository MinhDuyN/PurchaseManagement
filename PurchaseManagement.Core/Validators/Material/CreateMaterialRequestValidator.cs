using FluentValidation;
using PurchaseManagement.Shared.DTOs.Material;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Validators.Material
{
    public class CreateMaterialRequestValidator: AbstractValidator<CreateMaterialRequest>
    {
        public CreateMaterialRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .WithMessage("Tên vật tư không được để trống. / Material name is required.")
                .WithErrorCode("MATERIAL_NAME_REQUIRED")
                .MinimumLength(2)
                .WithMessage("Tên vật tư phải có ít nhất 2 ký tự. / Material name must be at least 2 characters.")
                .WithErrorCode("MATERIAL_NAME_TOO_SHORT")
                .MaximumLength(200)
                .WithMessage("Tên vật tư không được vượt quá 200 ký tự. / Material name must not exceed 200 characters.")
                .WithErrorCode("MATERIAL_NAME_TOO_LONG");

            RuleFor(x => x.Unit)
                .NotEmpty()
                .WithMessage("Đơn vị tính không được để trống. / Unit is required.")
                .WithErrorCode("MATERIAL_UNIT_REQUIRED")
                .MaximumLength(20)
                .WithMessage("Đơn vị tính không được vượt quá 20 ký tự. / Unit must not exceed 20 characters.")
                .WithErrorCode("MATERIAL_UNIT_TOO_LONG");

            RuleFor(x => x.CategoryId)
                .GreaterThan(0)
                .WithMessage("Danh mục vật tư không hợp lệ. / Material category is invalid.")
                .WithErrorCode("MATERIAL_CATEGORY_INVALID");

            RuleFor(x => x.MinStockQty)
                .GreaterThanOrEqualTo(0)
                .WithMessage("Số lượng tồn kho tối thiểu không được âm. / Minimum stock quantity cannot be negative.")
                .WithErrorCode("MATERIAL_MIN_STOCK_INVALID");

            RuleFor(x => x.MinStockQty)
                .PrecisionScale(12, 2, true)
                .WithMessage("Tồn tối thiểu chỉ được có tối đa 10 chữ số phần nguyên và 2 chữ số thập phân. / Minimum stock allows at most 10 integer digits and 2 decimal places.")
                .WithErrorCode("MATERIAL_MIN_STOCK_SCALE_INVALID");

            RuleFor(x => x.Description)
                .MaximumLength(500)
                .WithMessage("Mô tả không được vượt quá 500 ký tự. / Description must not exceed 500 characters.")
                .WithErrorCode("MATERIAL_DESCRIPTION_TOO_LONG");
        }
    }
}
