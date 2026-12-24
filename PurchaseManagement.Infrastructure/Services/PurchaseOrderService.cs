using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PurchaseManagement.Shared.DTOs.PurchaseOrder;
using PurchaseManagement.Shared.Exceptions;
using PurchaseManagement.Core.Entities;
using Microsoft.Extensions.Logging;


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

        private async Task<string> GeneratePONumberAsync(DateTime now)
        {
            var prefix = $"PO-{now:yyyy}-{now:MM}-";

            var lastPONumber = await _unitOfWork.PurchaseOrders
                .GetLastPONumberAsync(prefix);

            var sequence = 1;

            if (!string.IsNullOrEmpty(lastPONumber))
            {
                var number = lastPONumber.Substring(prefix.Length);

                if (int.TryParse(number, out var lastNumber))
                {
                    sequence = lastNumber + 1;
                }
            }

            return $"{prefix}{sequence:D3}";
        }

        public async Task<int> CreateAsync(CreatePurchaseOrderRequest request)
        {
            var supplier = await _unitOfWork.Suppliers.GetByIdAsync(
                request.SupplierId);

            if (supplier == null || !supplier.IsActive)
            {
                throw new NotFoundException(
                    "Supplier not found or inactive.",
                    "SUPPLIER_NOT_FOUND");
            }

            // 1. Prevent creating a Purchase Order for a blacklisted supplier
            if (supplier.Status == "Blacklisted")
            {
                throw new ConflictException(
                    "Supplier is blacklisted.",
                    "SUPPLIER_BLACKLISTED");
            }

            foreach (var item in request.Items)
            {
                var material = await _unitOfWork.Materials.GetByIdAsync(
                    item.MaterialId);

                if (material == null)
                {
                    throw new NotFoundException(
                        "Material not found.",
                        "MATERIAL_NOT_FOUND");
                }
            }

            if (!_currentUserService.UserId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "Current user is not available.");
            }

            var now = DateTime.Now;

            var poNumber = await GeneratePONumberAsync(now);

            var currency = request.Currency.Trim().ToUpperInvariant();

            var exchangeRate = currency == "VND"
                ? 1m
                : request.ExchangeRate;

            var totalAmount = request.Items.Sum(item =>
                item.Quantity * item.UnitPrice);

            var totalAmountVnd = totalAmount * exchangeRate;

            var purchaseOrder = new PurchaseOrder
            {
                Ponumber = poNumber,
                SupplierId = request.SupplierId,
                CreatedByUserId = _currentUserService.UserId.Value,

                Status = "Draft",

                OrderDate = request.OrderDate,
                ExpectedDeliveryDate = request.ExpectedDeliveryDate,

                Currency = currency,
                ExchangeRate = exchangeRate,

                TotalAmount = totalAmount,
                TotalAmountVnd = totalAmountVnd,

                Notes = request.Notes,
                CreatedDate = now
            };

            foreach (var item in request.Items)
            {
                var purchaseOrderItem = new PurchaseOrderItem
                {
                    MaterialId = item.MaterialId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    ReceivedQty = 0,
                    RejectedQty = 0,
                    Notes = item.Notes
                };

                purchaseOrder.PurchaseOrderItems.Add(purchaseOrderItem);
            }

            await _unitOfWork.BeginTransactionAsync();

            try
            {
                await _unitOfWork.PurchaseOrders.AddAsync(purchaseOrder);

                await _unitOfWork.SaveChangesAsync();

                await _unitOfWork.CommitTransactionAsync();

                return purchaseOrder.Id;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        //public async Task<List<PurchaseOrderListResponse>> GetAllAsync(PurchaseOrderFilterRequest request)
        //{
        //    DateOnly? toDateExclusive = request.ToDate?.AddDays(1);

        //    var purchaseOrders = await _unitOfWork.PurchaseOrders
        //        .GetFilteredWithDetailsAsync(
        //            request.Statuses,
        //            request.SupplierId,
        //            request.FromDate,
        //            toDateExclusive);

        //    return purchaseOrders.Select(po => new PurchaseOrderListResponse
        //    {
        //        Id = po.Id,
        //        PONumber = po.Ponumber,

        //        SupplierId = po.SupplierId,
        //        SupplierCode = po.Supplier.Code,
        //        SupplierName = po.Supplier.Name,

        //        Status = po.Status,
        //        OrderDate = po.OrderDate,
        //        ExpectedDeliveryDate = po.ExpectedDeliveryDate,

        //        Currency = po.Currency,
        //        TotalAmount = po.TotalAmount,
        //        TotalAmountVnd = po.TotalAmountVnd,

        //        CreatedDate = po.CreatedDate
        //    }).ToList();
        //}

        public async Task<List<PurchaseOrderListResponse>> GetAllAsync(
        PurchaseOrderFilterRequest request)
        {
            DateOnly? toDateExclusive = request.ToDate?.AddDays(1);

            return await _unitOfWork.PurchaseOrders.GetFilteredListAsync(
                request.Statuses,
                request.SupplierId,
                request.FromDate,
                toDateExclusive);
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

            string? returnReason = null;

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

                returnReason = request.ReturnReason?.Trim();

                if (string.IsNullOrWhiteSpace(returnReason) ||
                    returnReason.Length < 10 ||
                    returnReason.Length > 500)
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
            else
            {
                throw new BusinessRuleException(
                    $"Cannot change PO status from {currentStatus} to {targetStatus}.",
                    "INVALID_STATUS_TRANSITION");
            }

            // 5. Update Purchase Order
            po.Status = targetStatus;
            po.UpdatedDate = DateTime.Now;

            // 6. Save database changes
            await _unitOfWork.SaveChangesAsync();

            // 7. Audit logging after successful database save
            if (targetStatus == "Draft" && currentStatus == "Submitted")
            {
                _logger.LogInformation(
                    "Purchase Order {PONumber} was returned to Draft. " +
                    "PreviousStatus: {PreviousStatus}, NewStatus: {NewStatus}, " +
                    "UserId: {UserId}, ReturnReason: {ReturnReason}",
                    po.Ponumber,
                    currentStatus,
                    targetStatus,
                    userId,
                    returnReason);
            }
            else
            {
                _logger.LogInformation(
                    "Purchase Order {PONumber} status changed. " +
                    "PreviousStatus: {PreviousStatus}, NewStatus: {NewStatus}, " +
                    "UserId: {UserId}",
                    po.Ponumber,
                    currentStatus,
                    targetStatus,
                    userId);
            }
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
            if (po.GoodsReceipts.Any(goodsReceipt =>
                goodsReceipt.Status == "Pending" ||
                goodsReceipt.Status == "QCInProgress" ||
                goodsReceipt.Status == "QCPassed"))
            {
                throw new ConflictException(
                    "Purchase Order cannot be cancelled while a Goods Receipt is Pending, QCInProgress or QCPassed.",
                    "PO_HAS_ACTIVE_GOODS_RECEIPT");
            }

            // 4. Validate cancellation reason
            var cancelReason = request.CancelReason?.Trim();

            if (string.IsNullOrWhiteSpace(cancelReason) ||
                cancelReason.Length < 10 ||
                cancelReason.Length > 500)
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


        //public async Task<List<PurchaseOrderListResponse>> GetPendingApprovalAsync()
        //{
        //    var purchaseOrders = await _unitOfWork.PurchaseOrders
        //        .GetFilteredWithDetailsAsync(
        //            new List<string> { "Submitted" },
        //            null,
        //            null,
        //            null);

        //    return purchaseOrders.Select(po => new PurchaseOrderListResponse
        //    {
        //        Id = po.Id,
        //        PONumber = po.Ponumber,

        //        SupplierId = po.SupplierId,
        //        SupplierCode = po.Supplier.Code,
        //        SupplierName = po.Supplier.Name,

        //        Status = po.Status,
        //        OrderDate = po.OrderDate,
        //        ExpectedDeliveryDate = po.ExpectedDeliveryDate,

        //        Currency = po.Currency,
        //        TotalAmount = po.TotalAmount,
        //        TotalAmountVnd = po.TotalAmountVnd,

        //        CreatedDate = po.CreatedDate
        //    }).ToList();
        //}

        public async Task<List<PurchaseOrderListResponse>> GetPendingApprovalAsync()
        {
            return await _unitOfWork.PurchaseOrders.GetFilteredListAsync(
                new List<string> { "Submitted" },
                null,
                null,
                null);
        }

    }
}
