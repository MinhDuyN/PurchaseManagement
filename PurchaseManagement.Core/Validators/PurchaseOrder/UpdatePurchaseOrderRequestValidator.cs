using FluentValidation;
using PurchaseManagement.Shared.DTOs.PurchaseOrder;

namespace PurchaseManagement.Core.Validators.PurchaseOrder
{
    public class UpdatePurchaseOrderRequestValidator : AbstractValidator<UpdatePurchaseOrderRequest>
    {
        public UpdatePurchaseOrderRequestValidator()
        {
            Include(new CreatePurchaseOrderRequestValidator());
        }
    }
}
