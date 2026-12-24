using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Shared.DTOs.GoodsReceipt;
using PurchaseManagement.Shared.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace PurchaseManagement.Infrastructure.Services
{
    public class GoodsReceiptService : IGoodsReceiptService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUserService;
        private readonly ILogger<GoodsReceiptService> _logger;

        public GoodsReceiptService(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService,
        ILogger<GoodsReceiptService> logger)
        {
            _unitOfWork = unitOfWork;
            _currentUserService = currentUserService;
            _logger = logger;
        }

        private async Task<string> GenerateGRNNumberAsync(DateTime now)
        {
            var prefix = $"GRN-{now:yyyy}-{now:MM}-";

            var lastGRNNumber = await _unitOfWork.GoodsReceipts
                .GetLastGRNNumberAsync(prefix);

            var sequence = 1;

            if (!string.IsNullOrEmpty(lastGRNNumber))
            {
                var number = lastGRNNumber.Substring(prefix.Length);

                if (int.TryParse(number, out var lastNumber))
                {
                    sequence = lastNumber + 1;
                }
            }

            return $"{prefix}{sequence:D6}";
        }

        public async Task<int> CreateAsync(CreateGoodsReceiptRequest request)
        {
            // 1. Validate current user
            if (!_currentUserService.UserId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "Current user is not available.");
            }

            var userId = _currentUserService.UserId.Value;

            // 2. Validate request items
            if (request.Items == null || !request.Items.Any())
            {
                throw new BusinessRuleException(
                    "Goods Receipt must contain at least one item.",
                    "GRN_EMPTY_ITEMS");
            }

            // Prevent duplicate PO Item IDs in the same request
            var duplicateItemIds = request.Items
                .GroupBy(x => x.PurchaseOrderItemId)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateItemIds.Any())
            {
                throw new BusinessRuleException(
                    "Duplicate PurchaseOrderItemId is not allowed.",
                    "GRN_DUPLICATE_PO_ITEM");
            }

            // 3. Get tracked Purchase Order with details
            var po = await _unitOfWork.PurchaseOrders
                .GetTrackedWithDetailsByIdAsync(request.PurchaseOrderId);

            if (po == null)
            {
                throw new NotFoundException(
                    "Purchase Order not found.",
                    "PURCHASE_ORDER_NOT_FOUND");
            }

            // 4. Validate PO status
            if (po.Status != "Ordered" &&
                po.Status != "PartialReceived")
            {
                throw new BusinessRuleException(
                    "Goods Receipt can only be created for Ordered or PartialReceived Purchase Orders.",
                    "INVALID_PO_STATUS_FOR_GRN");
            }

            // 5. Validate receipt date
            var today = DateOnly.FromDateTime(DateTime.Today);

            if (request.ReceiptDate > today)
            {
                throw new BusinessRuleException(
                    "ReceiptDate cannot be in the future.",
                    "INVALID_GRN_RECEIPT_DATE");
            }

            if (request.ReceiptDate < po.OrderDate)
            {
                throw new BusinessRuleException(
                    "ReceiptDate cannot be earlier than Purchase Order date.",
                    "INVALID_GRN_RECEIPT_DATE");
            }

            // 6. Validate each received item
            foreach (var requestItem in request.Items)
            {
                var poItem = po.PurchaseOrderItems
                    .FirstOrDefault(x =>
                        x.Id == requestItem.PurchaseOrderItemId);

                if (poItem == null)
                {
                    throw new BusinessRuleException(
                        $"Purchase Order Item {requestItem.PurchaseOrderItemId} does not belong to this Purchase Order.",
                        "PO_ITEM_NOT_FOUND");
                }

                if (requestItem.ReceivedQty <= 0)
                {
                    throw new BusinessRuleException(
                        "ReceivedQty must be greater than zero.",
                        "INVALID_GRN_RECEIVED_QTY");
                }

                // Quantity already accepted into inventory
                var acceptedQty = poItem.ReceivedQty;

                // Quantity in GRNs that have not completed stock update
                var outstandingQty = await _unitOfWork.GoodsReceipts
                    .GetOutstandingReceivedQtyAsync(poItem.Id);

                var remainingQty =
                    poItem.Quantity - acceptedQty - outstandingQty;

                if (requestItem.ReceivedQty > remainingQty)
                {
                    throw new BusinessRuleException(
                        $"ReceivedQty exceeds remaining quantity for PO Item {poItem.Id}. Remaining quantity: {remainingQty}.",
                        "GRN_EXCEEDS_REMAINING_QTY");
                }
            }

            // 7. Generate GRN Number
            var now = DateTime.Now;

            var grnNumber = await GenerateGRNNumberAsync(now);

            // 8. Calculate delivery timeliness
            var isOnTime =
                request.ReceiptDate <= po.ExpectedDeliveryDate;

            // 9. Create Goods Receipt entity
            var goodsReceipt = new GoodsReceipt
            {
                Grnnumber = grnNumber,

                PurchaseOrderId = po.Id,

                ReceivedByUserId = userId,

                ReceiptDate = request.ReceiptDate,

                Status = "Pending",

                IsOnTime = isOnTime,

                DeliveryNote = request.DeliveryNote?.Trim(),

                Notes = request.Notes?.Trim(),

                CreatedDate = now
            };

            // 10. Create Goods Receipt Items
            foreach (var requestItem in request.Items)
            {
                var poItem = po.PurchaseOrderItems
                    .First(x => x.Id == requestItem.PurchaseOrderItemId);

                goodsReceipt.GoodsReceiptItems.Add(
                    new GoodsReceiptItem
                    {
                        PurchaseOrderItemId = poItem.Id,

                        MaterialId = poItem.MaterialId,

                        ReceivedQty = requestItem.ReceivedQty,

                        Notes = requestItem.Notes?.Trim()
                    });
            }

            // 11. Touch PO and save receipt in one transaction
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                po.UpdatedDate = now;

                await _unitOfWork.GoodsReceipts.AddAsync(goodsReceipt);

                await _unitOfWork.SaveChangesAsync();

                await _unitOfWork.CommitTransactionAsync();

                return goodsReceipt.Id;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }


        public async Task SubmitQCAsync(
            int id,
            SubmitGoodsReceiptQCRequest request)
        {
            // 1. Validate current user
            if (!_currentUserService.UserId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "Current user is not available.");
            }

            var userId = _currentUserService.UserId.Value;

            if (_currentUserService.RoleName != "Warehouse")
            {
                throw new ForbiddenException(
                    "Only Warehouse users can submit QC results.",
                    "FORBIDDEN");
            }

            // 2. Validate GRN ID
            if (id <= 0)
            {
                throw new BusinessRuleException(
                    "Goods Receipt ID must be greater than zero.",
                    "INVALID_GRN_ID");
            }

            // 3. Validate request
            if (request == null)
            {
                throw new BusinessRuleException(
                    "QC request cannot be null.",
                    "QC_REQUEST_REQUIRED");
            }

            if (request.Items == null || !request.Items.Any())
            {
                throw new BusinessRuleException(
                    "QC request must contain at least one item.",
                    "QC_EMPTY_ITEMS");
            }

            // Prevent null items inside request
            if (request.Items.Any(x => x == null))
            {
                throw new BusinessRuleException(
                    "QC request cannot contain null items.",
                    "QC_NULL_ITEM");
            }

            // 4. Get tracked Goods Receipt
            var goodsReceipt = await _unitOfWork.GoodsReceipts
                .GetForQCUpdateByIdAsync(id);

            if (goodsReceipt == null)
            {
                throw new NotFoundException(
                    "Goods Receipt not found.",
                    "GOODS_RECEIPT_NOT_FOUND");
            }

            // 5. Validate GRN status
            if (goodsReceipt.Status != "Pending" &&
                goodsReceipt.Status != "QCInProgress")
            {
                throw new ConflictException(
                    "Goods Receipt cannot be inspected in its current status.",
                    "GRN_INVALID_STATUS_FOR_QC");
            }

            // 6. Validate Purchase Order status
            if (goodsReceipt.PurchaseOrder.Status != "Ordered" &&
                goodsReceipt.PurchaseOrder.Status != "PartialReceived")
            {
                throw new ConflictException(
                    "Purchase Order must be Ordered or PartialReceived before submitting QC results.",
                    "INVALID_PO_STATUS_FOR_QC");
            }

            // 7. Validate duplicate GoodsReceiptItem IDs
            var duplicateItemIds = request.Items
                .GroupBy(x => x.GoodsReceiptItemId)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateItemIds.Any())
            {
                throw new BusinessRuleException(
                    "Duplicate GoodsReceiptItemId is not allowed.",
                    "QC_DUPLICATE_ITEM");
            }

            // 8. Validate request contains all GRN items
            var grnItemIds = goodsReceipt.GoodsReceiptItems
                .Select(x => x.Id)
                .OrderBy(x => x)
                .ToList();

            var requestItemIds = request.Items
                .Select(x => x.GoodsReceiptItemId)
                .OrderBy(x => x)
                .ToList();

            if (!grnItemIds.SequenceEqual(requestItemIds))
            {
                throw new BusinessRuleException(
                    "QC request must contain all Goods Receipt items.",
                    "QC_ITEMS_MISMATCH");
            }

            // 9. Validate each QC item
            foreach (var requestItem in request.Items)
            {
                var grnItem = goodsReceipt.GoodsReceiptItems
                    .First(x => x.Id == requestItem.GoodsReceiptItemId);

                // Prevent duplicate QC submission
                if (grnItem.Qcresult != null)
                {
                    throw new ConflictException(
                        $"QC result already exists for GoodsReceiptItem {grnItem.Id}.",
                        "QC_ALREADY_EXISTS");
                }

                if (requestItem.SampleQty <= 0 ||
                    requestItem.SampleQty > grnItem.ReceivedQty)
                {
                    throw new BusinessRuleException(
                        $"SampleQty must be greater than zero and cannot exceed ReceivedQty for item {grnItem.Id}.",
                        "QC_INVALID_SAMPLE_QTY");
                }

                if (requestItem.PassedQty < 0 ||
                    requestItem.FailedQty < 0)
                {
                    throw new BusinessRuleException(
                        "PassedQty and FailedQty cannot be negative.",
                        "QC_INVALID_QTY");
                }

                if (requestItem.PassedQty + requestItem.FailedQty
                    != requestItem.SampleQty)
                {
                    throw new BusinessRuleException(
                        "PassedQty + FailedQty must equal SampleQty.",
                        "QC_SAMPLE_QTY_MISMATCH");
                }

                if (requestItem.FailedQty > 0 &&
                    string.IsNullOrWhiteSpace(requestItem.FailureReason))
                {
                    throw new BusinessRuleException(
                        "FailureReason is required when FailedQty is greater than zero.",
                        "QC_FAILURE_REASON_REQUIRED");
                }

                if (requestItem.FailureReason?.Length > 500 ||
                    requestItem.Notes?.Length > 500)
                {
                    throw new BusinessRuleException(
                        "FailureReason and Notes cannot exceed 500 characters.",
                        "QC_INVALID_TEXT_LENGTH");
                }

                if (requestItem.Result != "Pass" &&
                    requestItem.Result != "Fail" &&
                    requestItem.Result != "ConditionalPass")
                {
                    throw new BusinessRuleException(
                        "QC Result must be Pass, Fail or ConditionalPass.",
                        "QC_INVALID_RESULT");
                }
            }

            // 10. Determine overall QC result
            var hasFail = request.Items
                .Any(x => x.Result == "Fail");

            var hasConditionalPass = request.Items
                .Any(x => x.Result == "ConditionalPass");

            if (hasConditionalPass &&
                !hasFail &&
                !request.AcceptConditionalPass.HasValue)
            {
                throw new BusinessRuleException(
                    "Warehouse must decide whether to accept ConditionalPass.",
                    "QC_CONDITIONAL_DECISION_REQUIRED");
            }

            var isQCPassed =
                !hasFail &&
                (!hasConditionalPass ||
                 request.AcceptConditionalPass == true);

            // 11. Save QC results in transaction
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                foreach (var requestItem in request.Items)
                {
                    var grnItem = goodsReceipt.GoodsReceiptItems
                        .First(x => x.Id == requestItem.GoodsReceiptItemId);

                    grnItem.Qcresult = new Qcresult
                    {
                        InspectedByUserId = userId,

                        InspectedDate = DateOnly.FromDateTime(DateTime.Today),

                        SampleQty = requestItem.SampleQty,

                        PassedQty = requestItem.PassedQty,

                        FailedQty = requestItem.FailedQty,

                        FailureReason = requestItem.FailureReason?.Trim(),

                        Result = requestItem.Result,

                        Notes = requestItem.Notes?.Trim()
                    };

                    // Record rejected quantity once during QC
                    grnItem.PurchaseOrderItem.RejectedQty +=
                        requestItem.FailedQty;
                }

                goodsReceipt.Status = isQCPassed
                    ? "QCPassed"
                    : "QCFailed";

                await _unitOfWork.SaveChangesAsync();

                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task UpdateStockAsync(int id)
        {
            // 1. Validate ID
            if (id <= 0)
            {
                throw new BusinessRuleException(
                    "Goods Receipt ID must be greater than zero.",
                    "INVALID_GRN_ID");
            }

            // 2. Validate current user
            var userId = _currentUserService.UserId;

            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "Current user is not available.");
            }

            // 3. Validate Warehouse role
            if (_currentUserService.RoleName != "Warehouse")
            {
                throw new ForbiddenException(
                    "Only Warehouse can update stock.",
                    "FORBIDDEN");
            }

            // 4. Load GRN with related data
            var goodsReceipt = await _unitOfWork.GoodsReceipts
                .GetForStockUpdateByIdAsync(id);

            if (goodsReceipt == null)
            {
                throw new NotFoundException(
                    "Goods Receipt not found.",
                    "GOODS_RECEIPT_NOT_FOUND");
            }

            // 5. Only QCPassed GRN can update stock
            if (goodsReceipt.Status != "QCPassed")
            {
                throw new ConflictException(
                    "Goods Receipt must have QCPassed status before updating stock.",
                    "GRN_INVALID_STATUS_FOR_STOCK_UPDATE");
            }

            // 6. Validate Purchase Order status
            if (goodsReceipt.PurchaseOrder.Status != "Ordered" &&
                goodsReceipt.PurchaseOrder.Status != "PartialReceived")
            {
                throw new ConflictException(
                    "Purchase Order must be Ordered or PartialReceived before updating stock.",
                    "INVALID_PO_STATUS_FOR_STOCK_UPDATE");
            }

            // 7. Validate QC results
            if (goodsReceipt.GoodsReceiptItems == null ||
                !goodsReceipt.GoodsReceiptItems.Any())
            {
                throw new BusinessRuleException(
                    "Goods Receipt has no items.",
                    "GRN_NO_ITEMS");
            }

            foreach (var item in goodsReceipt.GoodsReceiptItems)
            {
                if (item.Qcresult == null)
                {
                    throw new ConflictException(
                        $"QC result is missing for GoodsReceiptItem {item.Id}.",
                        "QC_RESULT_NOT_FOUND");
                }

                if (item.Material == null ||
                    item.PurchaseOrderItem == null)
                {
                    throw new ConflictException(
                        $"Related Material or PurchaseOrderItem not found for GoodsReceiptItem {item.Id}.",
                        "GRN_ITEM_RELATIONSHIP_NOT_FOUND");
                }

                if (item.Qcresult.PassedQty < 0)
                {
                    throw new BusinessRuleException(
                        "PassedQty cannot be negative.",
                        "QC_INVALID_PASSED_QTY");
                }

                if (item.Qcresult.FailedQty < 0 ||
                    item.Qcresult.FailedQty > item.ReceivedQty)
                {
                    throw new BusinessRuleException(
                        "FailedQty must be between zero and ReceivedQty.",
                        "QC_INVALID_FAILED_QTY");
                }
            }

            // 8. Update stock and PO received quantity
            await _unitOfWork.BeginTransactionAsync();

            try
            {
                foreach (var item in goodsReceipt.GoodsReceiptItems)
                {
                    var acceptedQty =
                        item.ReceivedQty - item.Qcresult.FailedQty;

                    var newStock = item.Material.CurrentStock + acceptedQty;

                    if (newStock < 0)
                    {
                        throw new BusinessRuleException(
                            "Material stock cannot be negative.",
                            "MATERIAL_STOCK_NEGATIVE");
                    }

                    item.Material.CurrentStock = newStock;

                    item.Material.UpdatedDate = DateTime.Now;

                    item.PurchaseOrderItem.ReceivedQty += acceptedQty;
                }

                // 9. Update GRN status
                goodsReceipt.Status = "StockUpdated";

                // 10. Update PO status
                var totalReceivedQty = goodsReceipt.PurchaseOrder
                    .PurchaseOrderItems
                    .Sum(item => item.ReceivedQty);

                var totalOrderQty = goodsReceipt.PurchaseOrder
                    .PurchaseOrderItems
                    .Sum(item => item.Quantity);

                goodsReceipt.PurchaseOrder.Status =
                    totalReceivedQty >= totalOrderQty
                        ? "FullyReceived"
                        : "PartialReceived";

                goodsReceipt.PurchaseOrder.UpdatedDate = DateTime.Now;

                await _unitOfWork.SaveChangesAsync();

                await _unitOfWork.CommitTransactionAsync();
                _logger.LogInformation(
                "Goods Receipt stock updated successfully. " +
                "GRNId: {GRNId}, UserId: {UserId}, ItemsUpdated: {ItemsUpdated}, Timestamp: {Timestamp}",
                goodsReceipt.Id,
                userId.Value,
                goodsReceipt.GoodsReceiptItems.Count,
                DateTime.Now);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task<List<GoodsReceiptListResponse>> GetAllAsync(GoodsReceiptFilterRequest request)
        {
            DateOnly? toDateExclusive = request.ToDate?.AddDays(1);

            var goodsReceipts = await _unitOfWork.GoodsReceipts
                .GetFilteredListAsync(
                    request.PurchaseOrderId,
                    request.Status,
                    request.FromDate,
                    toDateExclusive);

            return goodsReceipts.Select(gr => new GoodsReceiptListResponse
            {
                Id = gr.Id,

                GRNNumber = gr.Grnnumber,

                PurchaseOrderId = gr.PurchaseOrderId,

                PONumber = gr.PurchaseOrder.Ponumber,

                SupplierName = gr.PurchaseOrder.Supplier.Name,

                ReceivedByName = gr.ReceivedByUser.FullName,

                ReceiptDate = gr.ReceiptDate,

                Status = gr.Status,

                IsOnTime = gr.IsOnTime,

                CreatedDate = gr.CreatedDate
            }).ToList();
        }


        public async Task<GoodsReceiptDetailResponse> GetByIdAsync(int id)
        {
            if (id <= 0)
            {
                throw new BusinessRuleException(
                    "Goods Receipt ID must be greater than zero.",
                    "INVALID_GRN_ID");
            }

            var goodsReceipt = await _unitOfWork.GoodsReceipts
                .GetWithDetailsByIdAsync(id);

            if (goodsReceipt == null)
            {
                throw new NotFoundException(
                    "Goods Receipt not found.",
                    "GOODS_RECEIPT_NOT_FOUND");
            }

            return new GoodsReceiptDetailResponse
            {
                Id = goodsReceipt.Id,

                GRNNumber = goodsReceipt.Grnnumber,

                PurchaseOrderId = goodsReceipt.PurchaseOrderId,

                PONumber = goodsReceipt.PurchaseOrder.Ponumber,

                SupplierId = goodsReceipt.PurchaseOrder.SupplierId,

                SupplierName = goodsReceipt.PurchaseOrder.Supplier.Name,

                ReceivedByUserId = goodsReceipt.ReceivedByUserId,

                ReceivedByName = goodsReceipt.ReceivedByUser.FullName,

                ReceiptDate = goodsReceipt.ReceiptDate,

                Status = goodsReceipt.Status,

                IsOnTime = goodsReceipt.IsOnTime,

                DeliveryNote = goodsReceipt.DeliveryNote,

                Notes = goodsReceipt.Notes,

                CreatedDate = goodsReceipt.CreatedDate,

                Items = goodsReceipt.GoodsReceiptItems
                    .Select(item => new GoodsReceiptItemResponse
                    {
                        Id = item.Id,

                        PurchaseOrderItemId = item.PurchaseOrderItemId,

                        MaterialId = item.MaterialId,

                        MaterialCode = item.Material.Code,

                        MaterialName = item.Material.Name,

                        Unit = item.Material.Unit,

                        ReceivedQty = item.ReceivedQty,

                        Notes = item.Notes,

                        QCResult = item.Qcresult == null
                            ? null
                            : new GoodsReceiptQCResultResponse
                            {
                                Id = item.Qcresult.Id,

                                InspectedByUserId =
                                    item.Qcresult.InspectedByUserId,

                                InspectedDate =
                                    item.Qcresult.InspectedDate,

                                SampleQty =
                                    item.Qcresult.SampleQty,

                                PassedQty =
                                    item.Qcresult.PassedQty,

                                FailedQty =
                                    item.Qcresult.FailedQty,

                                FailureReason =
                                    item.Qcresult.FailureReason,

                                Result =
                                    item.Qcresult.Result,

                                Notes =
                                    item.Qcresult.Notes
                            }
                    })
                    .ToList()
            };
        }



        public async Task<List<GoodsReceiptListResponse>> GetPendingQCAsync()
        {
            var goodsReceipts = await _unitOfWork.GoodsReceipts
                .GetPendingQCAsync();

            return goodsReceipts.Select(gr => new GoodsReceiptListResponse
            {
                Id = gr.Id,

                GRNNumber = gr.Grnnumber,

                PurchaseOrderId = gr.PurchaseOrderId,

                PONumber = gr.PurchaseOrder.Ponumber,

                SupplierName = gr.PurchaseOrder.Supplier.Name,

                ReceivedByName = gr.ReceivedByUser.FullName,

                ReceiptDate = gr.ReceiptDate,

                Status = gr.Status,

                IsOnTime = gr.IsOnTime,

                CreatedDate = gr.CreatedDate
            }).ToList();
        }

    }
}
