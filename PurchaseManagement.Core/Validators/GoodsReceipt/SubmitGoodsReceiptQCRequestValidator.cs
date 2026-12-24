using FluentValidation;
using PurchaseManagement.Shared.DTOs.GoodsReceipt;

namespace PurchaseManagement.Core.Validators.GoodsReceipt
{
    public class SubmitGoodsReceiptQCRequestValidator : AbstractValidator<SubmitGoodsReceiptQCRequest>
    {
        public SubmitGoodsReceiptQCRequestValidator()
        {
            // Các quy tắc QC còn lại phụ thuộc phiếu nhận nên kiểm tra ở service.
            RuleForEach(x => x.Items)
                .ChildRules(item =>
                {
                    item.RuleFor(x => x.SampleQty).PrecisionScale(12, 2, true).WithErrorCode("QC_QTY_SCALE_INVALID");
                    item.RuleFor(x => x.PassedQty).PrecisionScale(12, 2, true).WithErrorCode("QC_QTY_SCALE_INVALID");
                    item.RuleFor(x => x.FailedQty).PrecisionScale(12, 2, true).WithErrorCode("QC_QTY_SCALE_INVALID");
                });
        }
    }
}
