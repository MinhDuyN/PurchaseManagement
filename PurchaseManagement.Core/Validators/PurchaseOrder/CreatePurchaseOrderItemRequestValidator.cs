using FluentValidation;
using PurchaseManagement.Shared.DTOs.PurchaseOrder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Validators.PurchaseOrder
{
    public class CreatePurchaseOrderItemRequestValidator : AbstractValidator<CreatePurchaseOrderItemRequest>
    {
        public CreatePurchaseOrderItemRequestValidator()
        {
            RuleFor(x => x.MaterialId)
                .GreaterThan(0)
                .WithMessage("Mã vật tư không hợp lệ. / Material ID must be greater than 0.")
                .WithErrorCode("PO_ITEM_MATERIAL_ID_INVALID");

            RuleFor(x => x.Quantity)
                .GreaterThan(0)
                .WithMessage("Số lượng đặt hàng phải lớn hơn 0. / Order quantity must be greater than 0.")
                .WithErrorCode("PO_ITEM_QUANTITY_INVALID")
                .LessThanOrEqualTo(999999)
                .WithMessage("Số lượng đặt hàng không được vượt quá 999999. / Order quantity must not exceed 999999.")
                .WithErrorCode("PO_ITEM_QUANTITY_TOO_LARGE");

            RuleFor(x => x.UnitPrice)
                .GreaterThanOrEqualTo(0)
                .WithMessage("Đơn giá không được âm. / Unit price must be greater than or equal to 0.")
                .WithErrorCode("PO_ITEM_UNIT_PRICE_INVALID");
        }
    }
}
