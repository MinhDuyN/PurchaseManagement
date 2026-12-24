using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PurchaseManagement.Shared.DTOs.PurchaseOrder;
using PurchaseManagement.Shared.DTOs.Common;
using PurchaseManagement.Shared.Exceptions;
using PurchaseManagement.Core.Entities;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;


namespace PurchaseManagement.Infrastructure.Services
{
    public class PurchaseOrderService : IPurchaseOrderService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUserService;
        private readonly ILogger<PurchaseOrderService> _logger;
        public PurchaseOrderService(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUserService,
            ILogger<PurchaseOrderService> logger)
        {
            _unitOfWork = unitOfWork;
            _currentUserService = currentUserService;
            _logger = logger;
        }

        public async Task<int> CreateAsync(CreatePurchaseOrderRequest request)
        {
            if (!_currentUserService.UserId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "Current user is not available.");
            }

            var userId = _currentUserService.UserId.Value;

            await ProcurementGuard.GetUsableSupplierAsync(_unitOfWork, request.SupplierId);

            await ProcurementGuard.EnsureMaterialsActiveAsync(
                _unitOfWork, request.Items.Select(x => x.MaterialId));

            var now = DateTime.Now;

            var purchaseOrder = new PurchaseOrder
            {
                CreatedByUserId = userId,
                Status = "Draft",
                CreatedDate = now,
                PurchaseOrderItems = BuildItems(request)
            };

            ApplyHeader(purchaseOrder, request);

            return await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                purchaseOrder.Ponumber = await _unitOfWork.DocumentNumbers
                    .NextAsync($"PO-{now:yyyy-MM}-", 3);

                await _unitOfWork.PurchaseOrders.AddAsync(purchaseOrder);

                await _unitOfWork.SaveChangesAsync();

                _unitOfWork.StatusHistories.Add(
                    DocumentTypes.PurchaseOrder, purchaseOrder.Id, null, "Draft", userId);

                await _unitOfWork.SaveChangesAsync();

                return purchaseOrder.Id;
            });
        }

        public async Task UpdateAsync(int id, UpdatePurchaseOrderRequest request)
        {
            var po = await _unitOfWork.PurchaseOrders
                .GetTrackedWithDetailsByIdAsync(id);

            if (po == null)
            {
                throw new NotFoundException(
                    "Purchase Order not found.",
                    "PURCHASE_ORDER_NOT_FOUND");
            }

            if (po.Status != "Draft")
            {
                throw new ConflictException(
                    "Only Draft Purchase Orders can be edited.",
                    "PO_NOT_EDITABLE");
            }

            if (po.QuotationId.HasValue && po.SupplierId != request.SupplierId)
            {
                throw new BusinessRuleException(
                    "Supplier cannot be changed because this Purchase Order was converted from a quotation.",
                    "PO_SUPPLIER_LOCKED_BY_QUOTATION");
            }

            await ProcurementGuard.GetUsableSupplierAsync(_unitOfWork, request.SupplierId);

            await ProcurementGuard.EnsureMaterialsActiveAsync(
                _unitOfWork, request.Items.Select(x => x.MaterialId));

            ApplyHeader(po, request);
            po.UpdatedDate = DateTime.Now;

            _unitOfWork.PurchaseOrders.ReplaceItems(po, BuildItems(request));

            await _unitOfWork.SaveChangesAsync();
        }

        private static void ApplyHeader(PurchaseOrder po, CreatePurchaseOrderRequest request)
        {
            var currency = request.Currency.Trim().ToUpperInvariant();

            var exchangeRate = currency == "VND" ? 1m : request.ExchangeRate;

            var (total, totalVnd) = PurchaseOrderAmounts.Calculate(
                request.Items.Select(x => (x.Quantity, x.UnitPrice)),
                exchangeRate);

            po.SupplierId = request.SupplierId;
            po.OrderDate = request.OrderDate;
            po.ExpectedDeliveryDate = request.ExpectedDeliveryDate;
            po.Currency = currency;
            po.ExchangeRate = exchangeRate;
            po.TotalAmount = total;
            po.TotalAmountVnd = totalVnd;
            po.Notes = request.Notes;
        }

        private static List<PurchaseOrderItem> BuildItems(CreatePurchaseOrderRequest request)
        {
            return request.Items.Select(item => new PurchaseOrderItem
            {
                MaterialId = item.MaterialId,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                ReceivedQty = 0,
                RejectedQty = 0,
                Notes = item.Notes
            }).ToList();
        }

        public async Task<PagedResponse<PurchaseOrderListResponse>> GetAllAsync(
            PurchaseOrderFilterRequest request)
        {
            request.Normalize();

            var (items, totalCount) = await _unitOfWork.PurchaseOrders.GetFilteredListAsync(
                request.Statuses,
                request.SupplierId,
                request.FromDate,
                request.ToDate?.AddDays(1),
                request.Page,
                request.PageSize);

            return new PagedResponse<PurchaseOrderListResponse>(items, totalCount, request);
        }

        public async Task<List<StatusHistoryResponse>> GetHistoryAsync(int id)
        {
            if (!await _unitOfWork.PurchaseOrders.ExistsAsync(x => x.Id == id))
            {
                throw new NotFoundException(
                    "Purchase Order not found.",
                    "PURCHASE_ORDER_NOT_FOUND");
            }

            return await _unitOfWork.StatusHistories
                .GetResponsesAsync(DocumentTypes.PurchaseOrder, id);
        }

        public async Task<PurchaseOrderDetailResponse?> GetByIdAsync(int id)
        {
            var po = await _unitOfWork.PurchaseOrders
                .GetWithDetailsByIdAsync(id);

            if (po == null)
            {
                throw new NotFoundException(
                    "Purchase Order not found.",
                    "PURCHASE_ORDER_NOT_FOUND");
            }

            return new PurchaseOrderDetailResponse
            {
                Id = po.Id,
                PONumber = po.Ponumber,

                SupplierId = po.SupplierId,
                SupplierCode = po.Supplier.Code,
                SupplierName = po.Supplier.Name,

                QuotationId = po.QuotationId,
                CreatedByUserId = po.CreatedByUserId,

                Status = po.Status,
                OrderDate = po.OrderDate,
                ExpectedDeliveryDate = po.ExpectedDeliveryDate,
                ActualDeliveryDate = po.ActualDeliveryDate,

                Currency = po.Currency,
                ExchangeRate = po.ExchangeRate,
                TotalAmount = po.TotalAmount,
                TotalAmountVnd = po.TotalAmountVnd,

                Notes = po.Notes,
                CreatedDate = po.CreatedDate,

                Items = po.PurchaseOrderItems.Select(item =>
                    new PurchaseOrderItemResponse
                    {
                        Id = item.Id,
                        MaterialId = item.MaterialId,

                        MaterialCode = item.Material.Code,
                        MaterialName = item.Material.Name,
                        Unit = item.Material.Unit,

                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        TotalPrice = item.TotalPrice,

                        ReceivedQty = item.ReceivedQty,
                        RejectedQty = item.RejectedQty,
                        Notes = item.Notes
                    }).ToList(),

                GoodsReceipts = po.GoodsReceipts.Select(grn =>
                    new PurchaseOrderGoodsReceiptResponse
                    {
                        Id = grn.Id,
                        GRNNumber = grn.Grnnumber,
                        ReceiptDate = grn.ReceiptDate,
                        Status = grn.Status,
                        DeliveryNote = grn.DeliveryNote,
                        IsOnTime = grn.IsOnTime,
                        Notes = grn.Notes
                    }).ToList()
            };
        }


        public async Task<DeliveryStatusResponse> GetDeliveryStatusAsync(int id)
        {
            // 1. Get Purchase Order with details
            var po = await _unitOfWork.PurchaseOrders
                .GetWithDetailsByIdAsync(id);

            if (po == null)
            {
                throw new NotFoundException(
                    "Purchase Order not found.",
                    "PURCHASE_ORDER_NOT_FOUND");
            }

            // 2. Map delivery status for each item
            var items = po.PurchaseOrderItems.Select(item =>
            {
                var remainingQty = item.Quantity - item.ReceivedQty;

                var progressPct = item.Quantity > 0
                    ? item.ReceivedQty / item.Quantity * 100m
                    : 0m;

                return new DeliveryStatusItemResponse
                {
                    MaterialId = item.MaterialId,
                    MaterialName = item.Material.Name,

                    OrderedQty = item.Quantity,
                    ReceivedQty = item.ReceivedQty,
                    RejectedQty = item.RejectedQty,

                    RemainingQty = remainingQty,
                    ProgressPct = Math.Round(progressPct, 2)
                };
            }).ToList();

            // 3. Calculate overall delivery progress
            var totalOrderedQty = po.PurchaseOrderItems
                .Sum(item => item.Quantity);

            var totalReceivedQty = po.PurchaseOrderItems
                .Sum(item => item.ReceivedQty);

            var overallProgressPct = totalOrderedQty > 0
                ? totalReceivedQty / totalOrderedQty * 100m
                : 0m;

            // 4. Check overdue status
            var today = DateOnly.FromDateTime(DateTime.Today);

            var isOverdue =
                (po.Status == "Ordered" ||
                 po.Status == "PartialReceived")
                && po.ExpectedDeliveryDate < today;

            // 5. Return response
            return new DeliveryStatusResponse
            {
                PoId = po.Id,
                PoStatus = po.Status,

                Items = items,

                OverallProgressPct = Math.Round(
                    overallProgressPct, 2),

                IsOverdue = isOverdue
            };
        }


        public async Task UpdateStatusAsync(int id,UpdatePurchaseOrderStatusRequest request)
        {
            // 1. Get tracked Purchase Order
            var po = await _unitOfWork.PurchaseOrders
                .GetTrackedWithDetailsByIdAsync(id);

            if (po == null)
            {
                throw new NotFoundException(
                    "Purchase Order not found.",
                    "PURCHASE_ORDER_NOT_FOUND");
            }

            // 2. Get current user information
            if (!_currentUserService.UserId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "Current user is not available.");
            }

            var userId = _currentUserService.UserId.Value;
            var roleName = _currentUserService.RoleName;

            // 3. Validate target status
            var currentStatus = po.Status;
            var targetStatus = request.NewStatus?.Trim();

            if (string.IsNullOrWhiteSpace(targetStatus))
            {
                throw new BusinessRuleException(
                    "Target status is required.",
                    "INVALID_TARGET_STATUS");
            }

            bool isBuyerOrAbove =
                roleName == "Buyer" ||
                roleName == "PurchaseManager" ||
                roleName == "Admin";

            bool isPurchaseManagerOrAbove =
                roleName == "PurchaseManager" ||
                roleName == "Admin";

            string? reason = null;

            // 4. Validate transition and permission
            if (currentStatus == "Draft" && targetStatus == "Submitted")
            {
                if (!isBuyerOrAbove)
                {
                    throw new ForbiddenException(
                        "You do not have permission to submit this PO.",
                        "FORBIDDEN_STATUS_TRANSITION");
                }

                if (!po.PurchaseOrderItems.Any())
                {
                    throw new BusinessRuleException(
                        "Purchase Order must contain at least one item before submission.",
                        "PO_EMPTY_ITEMS");
                }

                if (po.TotalAmount <= 0)
                {
                    throw new BusinessRuleException(
                        "Purchase Order total amount must be greater than zero.",
                        "INVALID_PO_TOTAL_AMOUNT");
                }
            }
            else if (currentStatus == "Submitted" && targetStatus == "Approved")
            {
                if (!isPurchaseManagerOrAbove)
                {
                    throw new ForbiddenException(
                        "Only PurchaseManager or Admin can approve a PO.",
                        "FORBIDDEN_STATUS_TRANSITION");
                }

                // Người duyệt phải khác người submit; PO tạo trực tiếp thì khác cả người tạo.
                // PO convert từ báo giá do PurchaseManager bấm convert, nên chỉ xét người submit.
                var submittedByUserId = await _unitOfWork.StatusHistories
                    .GetLastActorAsync(DocumentTypes.PurchaseOrder, po.Id, "Submitted");

                if (submittedByUserId == userId ||
                    (po.QuotationId == null && po.CreatedByUserId == userId))
                {
                    throw new ForbiddenException(
                        "You cannot approve a Purchase Order that you created or submitted.",
                        "PO_SELF_APPROVAL_FORBIDDEN");
                }

                po.ApprovedByUserId = userId;
            }
            else if (currentStatus == "Submitted" && targetStatus == "Draft")
            {
                if (!isPurchaseManagerOrAbove)
                {
                    throw new ForbiddenException(
                        "Only PurchaseManager or Admin can return a PO to Draft.",
                        "FORBIDDEN_STATUS_TRANSITION");
                }

                reason = request.ReturnReason?.Trim();

                if (!IsValidReason(reason))
                {
                    throw new BusinessRuleException(
                        "Return reason is required and must contain 10 to 500 characters.",
                        "INVALID_RETURN_REASON");
                }
            }
            else if (currentStatus == "Approved" && targetStatus == "Ordered")
            {
                if (!isBuyerOrAbove)
                {
                    throw new ForbiddenException(
                        "You do not have permission to mark this PO as Ordered.",
                        "FORBIDDEN_STATUS_TRANSITION");
                }
            }
            else if (currentStatus == "FullyReceived" && targetStatus == "Closed")
            {
                if (!isPurchaseManagerOrAbove)
                {
                    throw new ForbiddenException(
                        "Only PurchaseManager or Admin can close a PO.",
                        "FORBIDDEN_STATUS_TRANSITION");
                }
            }
            else if (currentStatus == "PartialReceived" && targetStatus == "Closed")
            {
                // Đóng thiếu: NCC không giao nốt phần còn lại.
                if (!isPurchaseManagerOrAbove)
                {
                    throw new ForbiddenException(
                        "Only PurchaseManager or Admin can close a PO.",
                        "FORBIDDEN_STATUS_TRANSITION");
                }

                if (HasActiveGoodsReceipt(po))
                {
                    throw new ConflictException(
                        "Purchase Order cannot be closed while a Goods Receipt is Pending, QCInProgress or QCPassed.",
                        "PO_HAS_ACTIVE_GOODS_RECEIPT");
                }

                reason = request.CloseReason?.Trim();

                if (!IsValidReason(reason))
                {
                    throw new BusinessRuleException(
                        "Close reason is required and must contain 10 to 500 characters when the PO is not fully received.",
                        "INVALID_CLOSE_REASON");
                }
            }
            else
            {
                throw new BusinessRuleException(
                    $"Cannot change PO status from {currentStatus} to {targetStatus}.",
                    "INVALID_STATUS_TRANSITION");
            }

            // 5. Update Purchase Order
            po.Status = targetStatus;
            po.UpdatedDate = DateTime.Now;

            // 6. Save the new status together with its history
            _unitOfWork.StatusHistories.Add(
                DocumentTypes.PurchaseOrder, po.Id, currentStatus, targetStatus, userId, reason);

            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "Purchase Order {PONumber} status changed. " +
                "PreviousStatus: {PreviousStatus}, NewStatus: {NewStatus}, " +
                "UserId: {UserId}, Reason: {Reason}",
                po.Ponumber,
                currentStatus,
                targetStatus,
                userId,
                reason);
        }

        private static bool IsValidReason([NotNullWhen(true)] string? reason)
        {
            return reason is { Length: >= 10 and <= 500 };
        }

        private static bool HasActiveGoodsReceipt(PurchaseOrder po)
        {
            return po.GoodsReceipts.Any(goodsReceipt =>
                goodsReceipt.Status == "Pending" ||
                goodsReceipt.Status == "QCInProgress" ||
                goodsReceipt.Status == "QCPassed");
        }

        public async Task CancelAsync(
            int id,
            CancelPurchaseOrderRequest request)
        {
            // 1. Get tracked Purchase Order
            var po = await _unitOfWork.PurchaseOrders
                .GetTrackedWithDetailsByIdAsync(id);

            if (po == null)
            {
                throw new NotFoundException(
                    "Purchase Order not found.",
                    "PURCHASE_ORDER_NOT_FOUND");
            }

            // 2. Check permission
            var roleName = _currentUserService.RoleName;

            if (roleName != "PurchaseManager" && roleName != "Admin")
            {
                throw new ForbiddenException(
                    "Only PurchaseManager or Admin can cancel a PO.",
                    "FORBIDDEN_CANCEL_PO");
            }

            // 3. Block cancellation while an active Goods Receipt exists
            if (HasActiveGoodsReceipt(po))
            {
                throw new ConflictException(
                    "Purchase Order cannot be cancelled while a Goods Receipt is Pending, QCInProgress or QCPassed.",
                    "PO_HAS_ACTIVE_GOODS_RECEIPT");
            }

            // 4. Validate cancellation reason
            var cancelReason = request.CancelReason?.Trim();

            if (!IsValidReason(cancelReason))
            {
                throw new BusinessRuleException(
                    "Cancel reason is required and must contain 10 to 500 characters.",
                    "INVALID_CANCEL_REASON");
            }

            // 5. Validate current status
            var currentStatus = po.Status;

            var cancellableStatuses = new[]
            {
                "Draft",
                "Submitted",
                "Approved",
                "Ordered"
            };

            if (!cancellableStatuses.Contains(currentStatus))
            {
                throw new BusinessRuleException(
                    $"Cannot cancel Purchase Order with status {currentStatus}.",
                    "INVALID_CANCEL_STATUS");
            }

            // 6. Get current user
            if (!_currentUserService.UserId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "Current user is not available.");
            }

            var userId = _currentUserService.UserId.Value;
            var now = DateTime.Now;

            // 7. Update Purchase Order
            po.Status = "Cancelled";
            po.CancelReason = cancelReason;
            po.CancelledDate = now;
            po.UpdatedDate = now;

            _unitOfWork.StatusHistories.Add(
                DocumentTypes.PurchaseOrder, po.Id, currentStatus, "Cancelled", userId, cancelReason);

            await _unitOfWork.SaveChangesAsync();

            // 8. Audit logging
            if (currentStatus == "Ordered")
            {
                _logger.LogWarning(
                    "Purchase Order {PONumber} was cancelled after being Ordered. " +
                    "UserId: {UserId}, Reason: {CancelReason}. " +
                    "Supplier cancellation confirmation is not tracked.",
                    po.Ponumber,
                    userId,
                    cancelReason);
            }
            else
            {
                _logger.LogInformation(
                    "Purchase Order {PONumber} was cancelled. " +
                    "PreviousStatus: {PreviousStatus}, UserId: {UserId}, Reason: {CancelReason}",
                    po.Ponumber,
                    currentStatus,
                    userId,
                    cancelReason);
            }
        }


        public async Task<List<PurchaseOrderListResponse>> GetPendingApprovalAsync()
        {
            return await _unitOfWork.PurchaseOrders.GetPendingApprovalAsync();
        }

    }
}
