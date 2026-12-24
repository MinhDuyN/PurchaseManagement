using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Shared.DTOs.Common;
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

            var now = DateTime.Now;

            // 7. Calculate delivery timeliness
            var isOnTime =
                request.ReceiptDate <= po.ExpectedDeliveryDate;

            // 8. Create Goods Receipt entity
            var goodsReceipt = new GoodsReceipt
            {
                PurchaseOrderId = po.Id,

                ReceivedByUserId = userId,

                ReceiptDate = request.ReceiptDate,

                Status = "Pending",

                IsOnTime = isOnTime,

                DeliveryNote = request.DeliveryNote?.Trim(),

                Notes = request.Notes?.Trim(),

                CreatedDate = now
            };

            // 9. Create Goods Receipt Items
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

            // 10. Number the receipt, touch the PO and save in one transaction.
            // Updating the PO bumps its rowversion, so two receipts created at the
            // same time cannot both use the same remaining quantity.
            return await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                goodsReceipt.Grnnumber = await _unitOfWork.DocumentNumbers
                    .NextAsync($"GRN-{now:yyyy-MM}-", 6);

                po.UpdatedDate = now;

                await _unitOfWork.GoodsReceipts.AddAsync(goodsReceipt);

                await _unitOfWork.SaveChangesAsync();

                _unitOfWork.StatusHistories.Add(
                    DocumentTypes.GoodsReceipt, goodsReceipt.Id, null, "Pending", userId);

                await _unitOfWork.SaveChangesAsync();

                return goodsReceipt.Id;
            });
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

                // Result must agree with the inspected quantities
                var isConsistent = requestItem.Result switch
                {
                    "Pass" => requestItem.FailedQty == 0,
                    "Fail" => requestItem.FailedQty > 0,
                    _ => requestItem.PassedQty > 0
                };

                if (!isConsistent)
                {
                    throw new BusinessRuleException(
                        "Pass requires FailedQty = 0, Fail requires FailedQty > 0 and ConditionalPass requires PassedQty > 0.",
                        "QC_RESULT_MISMATCH");
                }
            }

            // 10. ConditionalPass lines need an explicit decision
            var hasConditionalPass = request.Items
                .Any(x => x.Result == "ConditionalPass");

            if (hasConditionalPass && !request.AcceptConditionalPass.HasValue)
            {
                throw new BusinessRuleException(
                    "Warehouse must decide whether to accept ConditionalPass.",
                    "QC_CONDITIONAL_DECISION_REQUIRED");
            }

            // 11. Decide line by line, so one rejected line does not block the others
            foreach (var requestItem in request.Items)
            {
                var grnItem = goodsReceipt.GoodsReceiptItems
                    .First(x => x.Id == requestItem.GoodsReceiptItemId);

                var isAccepted =
                    requestItem.Result == "Pass" ||
                    (requestItem.Result == "ConditionalPass" &&
                     request.AcceptConditionalPass == true);

                var acceptedQty = isAccepted
                    ? grnItem.ReceivedQty - requestItem.FailedQty
                    : 0m;

                grnItem.Qcresult = new Qcresult
                {
                    InspectedByUserId = userId,

                    InspectedDate = DateOnly.FromDateTime(DateTime.Today),

                    SampleQty = requestItem.SampleQty,

                    PassedQty = requestItem.PassedQty,

                    FailedQty = requestItem.FailedQty,

                    AcceptedQty = acceptedQty,

                    FailureReason = requestItem.FailureReason?.Trim(),

                    Result = requestItem.Result,

                    Notes = requestItem.Notes?.Trim()
                };

                // Everything that is not accepted counts as rejected
                grnItem.PurchaseOrderItem.RejectedQty +=
                    grnItem.ReceivedQty - acceptedQty;
            }

            // 12. The receipt passes when at least one line can go to stock
            var previousStatus = goodsReceipt.Status;

            goodsReceipt.Status = goodsReceipt.GoodsReceiptItems
                .Any(x => x.Qcresult.AcceptedQty > 0)
                    ? "QCPassed"
                    : "QCFailed";

            _unitOfWork.StatusHistories.Add(
                DocumentTypes.GoodsReceipt, goodsReceipt.Id, previousStatus, goodsReceipt.Status, userId);

            await _unitOfWork.SaveChangesAsync();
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

            }

            // 8. Update stock, stock ledger and PO received quantity.
            // One SaveChanges call: everything is saved or nothing is.
            var now = DateTime.Now;

            foreach (var item in goodsReceipt.GoodsReceiptItems
                .Where(x => x.Qcresult.AcceptedQty > 0))
            {
                PostStock(
                    item,
                    item.Qcresult.AcceptedQty,
                    StockTransactionTypes.Receipt,
                    userId.Value,
                    null);

                item.PurchaseOrderItem.ReceivedQty += item.Qcresult.AcceptedQty;
            }

            // 9. Update GRN status
            goodsReceipt.Status = "StockUpdated";

            _unitOfWork.StatusHistories.Add(
                DocumentTypes.GoodsReceipt, goodsReceipt.Id, "QCPassed", "StockUpdated", userId);

            // 10. Update PO status
            RefreshPurchaseOrderStatus(goodsReceipt.PurchaseOrder, goodsReceipt.Grnnumber, userId.Value, now);

            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "Goods Receipt stock updated successfully. " +
                "GRNId: {GRNId}, UserId: {UserId}, ItemsUpdated: {ItemsUpdated}",
                goodsReceipt.Id,
                userId.Value,
                goodsReceipt.GoodsReceiptItems.Count(x => x.Qcresult.AcceptedQty > 0));
        }

        /// <summary>
        /// Đảo phiếu đã nhập kho: ghi dòng âm vào sổ kho, không xóa dòng nhập gốc.
        /// </summary>
        public async Task ReverseAsync(int id, ReverseGoodsReceiptRequest request)
        {
            if (!_currentUserService.UserId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "Current user is not available.");
            }

            var userId = _currentUserService.UserId.Value;

            var reason = request.Reason?.Trim();

            if (reason is not { Length: >= 10 and <= 500 })
            {
                throw new BusinessRuleException(
                    "Reversal reason is required and must contain 10 to 500 characters.",
                    "INVALID_REVERSAL_REASON");
            }

            var goodsReceipt = await _unitOfWork.GoodsReceipts
                .GetForStockUpdateByIdAsync(id);

            if (goodsReceipt == null)
            {
                throw new NotFoundException(
                    "Goods Receipt not found.",
                    "GOODS_RECEIPT_NOT_FOUND");
            }

            if (goodsReceipt.Status != "StockUpdated")
            {
                throw new ConflictException(
                    "Only a Goods Receipt that has updated stock can be reversed.",
                    "GRN_INVALID_STATUS_FOR_REVERSAL");
            }

            if (goodsReceipt.PurchaseOrder.Status != "PartialReceived" &&
                goodsReceipt.PurchaseOrder.Status != "FullyReceived")
            {
                throw new ConflictException(
                    "Goods Receipt cannot be reversed after its Purchase Order is closed.",
                    "INVALID_PO_STATUS_FOR_REVERSAL");
            }

            foreach (var item in goodsReceipt.GoodsReceiptItems)
            {
                var acceptedQty = item.Qcresult.AcceptedQty;

                if (acceptedQty > 0)
                {
                    PostStock(
                        item,
                        -acceptedQty,
                        StockTransactionTypes.ReceiptReversal,
                        userId,
                        reason);
                }

                item.PurchaseOrderItem.ReceivedQty -= acceptedQty;
                item.PurchaseOrderItem.RejectedQty -= item.ReceivedQty - acceptedQty;
            }

            goodsReceipt.Status = "Reversed";

            _unitOfWork.StatusHistories.Add(
                DocumentTypes.GoodsReceipt, goodsReceipt.Id, "StockUpdated", "Reversed", userId, reason);

            RefreshPurchaseOrderStatus(goodsReceipt.PurchaseOrder, goodsReceipt.Grnnumber, userId, DateTime.Now);

            await _unitOfWork.SaveChangesAsync();
        }

        /// <summary>Cập nhật tồn và ghi sổ kho cùng lúc, để tồn luôn giải thích được.</summary>
        private void PostStock(
            GoodsReceiptItem item,
            decimal quantity,
            string transactionType,
            int userId,
            string? notes)
        {
            var newStock = item.Material.CurrentStock + quantity;

            if (newStock < 0)
            {
                throw new ConflictException(
                    $"Material {item.Material.Code} does not have enough stock. Current stock: {item.Material.CurrentStock}.",
                    "MATERIAL_STOCK_NEGATIVE");
            }

            item.Material.CurrentStock = newStock;
            item.Material.UpdatedDate = DateTime.Now;

            _unitOfWork.StockTransactions.Add(new StockTransaction
            {
                MaterialId = item.MaterialId,
                TransactionType = transactionType,
                Quantity = quantity,
                BalanceAfter = newStock,
                GoodsReceiptItemId = item.Id,
                CreatedByUserId = userId,
                CreatedDate = DateTime.UtcNow,
                Notes = notes
            });
        }

        private void RefreshPurchaseOrderStatus(
            PurchaseOrder po, string grnNumber, int userId, DateTime now)
        {
            var newStatus =
                po.PurchaseOrderItems.All(x => x.ReceivedQty >= x.Quantity)
                    ? "FullyReceived"
                    : po.PurchaseOrderItems.Any(x => x.ReceivedQty > 0)
                        ? "PartialReceived"
                        : "Ordered";

            if (newStatus != po.Status)
            {
                _unitOfWork.StatusHistories.Add(
                    DocumentTypes.PurchaseOrder, po.Id, po.Status, newStatus, userId, $"Theo phiếu {grnNumber}");

                po.Status = newStatus;
            }

            po.UpdatedDate = now;
        }

        public async Task<List<StatusHistoryResponse>> GetHistoryAsync(int id)
        {
            if (!await _unitOfWork.GoodsReceipts.ExistsAsync(x => x.Id == id))
            {
                throw new NotFoundException(
                    "Goods Receipt not found.",
                    "GOODS_RECEIPT_NOT_FOUND");
            }

            return await _unitOfWork.StatusHistories
                .GetResponsesAsync(DocumentTypes.GoodsReceipt, id);
        }

        public async Task<PagedResponse<GoodsReceiptListResponse>> GetAllAsync(GoodsReceiptFilterRequest request)
        {
            request.Normalize();

            var (goodsReceipts, totalCount) = await _unitOfWork.GoodsReceipts
                .GetFilteredListAsync(
                    request.PurchaseOrderId,
                    request.Status,
                    request.FromDate,
                    request.ToDate?.AddDays(1),
                    request.Page,
                    request.PageSize);

            return new PagedResponse<GoodsReceiptListResponse>(
                goodsReceipts.Select(MapToListResponse), totalCount, request);
        }

        private static GoodsReceiptListResponse MapToListResponse(GoodsReceipt gr)
        {
            return new GoodsReceiptListResponse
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
            };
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

                                AcceptedQty =
                                    item.Qcresult.AcceptedQty,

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

            return goodsReceipts.Select(MapToListResponse).ToList();
        }

    }
}
