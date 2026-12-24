using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Shared.DTOs.Common;
using PurchaseManagement.Shared.DTOs.Quotation;
using PurchaseManagement.Shared.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Infrastructure.Services
{
    public class QuotationService : IQuotationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUserService;

        public QuotationService(IUnitOfWork unitOfWork,ICurrentUserService currentUserService)
        {
            _unitOfWork = unitOfWork;
            _currentUserService = currentUserService;
        }

        public async Task<PagedResponse<QuotationResponse>> GetAllAsync(QuotationFilterRequest filter)
        {
            filter.Normalize();

            await _unitOfWork.Quotations.ExpireOverdueAsync(Today);

            var (quotations, totalCount) = await _unitOfWork.Quotations
                .GetFilteredWithDetailsAsync(
                    filter.Status,
                    filter.SupplierId,
                    filter.FromDate?.ToDateTime(TimeOnly.MinValue),
                    filter.ToDate?.AddDays(1).ToDateTime(TimeOnly.MinValue),
                    filter.Page,
                    filter.PageSize);

            return new PagedResponse<QuotationResponse>(
                quotations.Select(MapToResponse), totalCount, filter);
        }

        private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

        public async Task<QuotationResponse> GetByIdAsync(int id)
        {
            await _unitOfWork.Quotations.ExpireOverdueAsync(Today);

            var quotation = await _unitOfWork.Quotations
                .GetWithDetailsByIdAsync(id);

            if (quotation == null)
            {
                throw new NotFoundException(
                    "Quotation not found.",
                    "QUOTATION_NOT_FOUND");
            }

            return MapToResponse(quotation);
        }

        public async Task<List<StatusHistoryResponse>> GetHistoryAsync(int id)
        {
            if (!await _unitOfWork.Quotations.ExistsAsync(x => x.Id == id))
            {
                throw new NotFoundException(
                    "Quotation not found.",
                    "QUOTATION_NOT_FOUND");
            }

            return await _unitOfWork.StatusHistories
                .GetResponsesAsync(DocumentTypes.Quotation, id);
        }

        private static QuotationResponse MapToResponse(Quotation quotation)
        {
            return new QuotationResponse
            {
                Id = quotation.Id,
                QuotationNumber = quotation.QuotationNumber,
                SupplierId = quotation.SupplierId,
                SupplierCode = quotation.Supplier?.Code ?? string.Empty,
                SupplierName = quotation.Supplier?.Name ?? string.Empty,
                CreatedByUserId = quotation.CreatedByUserId,
                Status = quotation.Status,
                ValidUntilDate = quotation.ValidUntilDate,
                Notes = quotation.Notes,
                CreatedDate = quotation.CreatedDate,
                UpdatedDate = quotation.UpdatedDate,

                Items = quotation.QuotationItems
                    .Select(item => new QuotationItemResponse
                    {
                        Id = item.Id,
                        MaterialId = item.MaterialId,
                        MaterialCode = item.Material?.Code ?? string.Empty,
                        MaterialName = item.Material?.Name ?? string.Empty,
                        MaterialUnit = item.Material?.Unit ?? string.Empty,
                        RequestedQty = item.RequestedQty,
                        UnitPrice = item.UnitPrice,
                        Currency = item.Currency,
                        DeliveryDays = item.DeliveryDays,
                        Notes = item.Notes
                    })
                    .ToList()
            };
        }

        public async Task<QuotationResponse> CreateAsync(
            CreateQuotationRequest request)
        {
            if (!_currentUserService.UserId.HasValue)
            {
                throw new UnauthorizedAccessException("Current user is not available.");
            }

            var userId = _currentUserService.UserId.Value;

            await ProcurementGuard.GetUsableSupplierAsync(_unitOfWork, request.SupplierId);

            await ProcurementGuard.EnsureMaterialsActiveAsync(
                _unitOfWork, request.Items.Select(x => x.MaterialId));

            var now = DateTime.Now;

            var quotation = new Quotation
            {
                SupplierId = request.SupplierId,
                CreatedByUserId = userId,
                Status = "Draft",
                ValidUntilDate = request.ValidUntilDate,
                Notes = request.Notes,
                CreatedDate = now,
                QuotationItems = request.Items.Select(item => new QuotationItem
                {
                    MaterialId = item.MaterialId,
                    RequestedQty = item.RequestedQty,
                    UnitPrice = item.UnitPrice,
                    Currency = item.Currency,
                    DeliveryDays = item.DeliveryDays,
                    Notes = item.Notes
                }).ToList()
            };

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                quotation.QuotationNumber = await _unitOfWork.DocumentNumbers
                    .NextAsync($"RFQ-{now:yyyy-MM}-", 6);

                await _unitOfWork.Quotations.AddAsync(quotation);

                await _unitOfWork.SaveChangesAsync();

                _unitOfWork.StatusHistories.Add(
                    DocumentTypes.Quotation, quotation.Id, null, "Draft", userId);

                await _unitOfWork.SaveChangesAsync();

                return quotation.Id;
            });

            return MapToResponse(
                (await _unitOfWork.Quotations.GetWithDetailsByIdAsync(quotation.Id))!);
        }

        /// <summary>Nhập giá nhà cung cấp phản hồi, khi báo giá đang ở Sent.</summary>
        public async Task<QuotationResponse> UpdatePricesAsync(
            int id, UpdateQuotationPricesRequest request)
        {
            await _unitOfWork.Quotations.ExpireOverdueAsync(Today);

            var quotation = await _unitOfWork.Quotations
                .GetWithDetailsByIdForUpdateAsync(id);

            if (quotation == null)
            {
                throw new NotFoundException(
                    "Quotation not found.",
                    "QUOTATION_NOT_FOUND");
            }

            if (quotation.Status != "Sent")
            {
                throw new ConflictException(
                    "Prices can only be entered while the quotation is Sent.",
                    "QUOTATION_PRICES_NOT_EDITABLE");
            }

            if (request.Items.GroupBy(x => x.QuotationItemId).Any(g => g.Count() > 1))
            {
                throw new BusinessRuleException(
                    "Duplicate QuotationItemId is not allowed.",
                    "QUOTATION_DUPLICATE_ITEM");
            }

            foreach (var price in request.Items)
            {
                var item = quotation.QuotationItems
                    .FirstOrDefault(x => x.Id == price.QuotationItemId);

                if (item == null)
                {
                    throw new BusinessRuleException(
                        $"Quotation Item {price.QuotationItemId} does not belong to this quotation.",
                        "QUOTATION_ITEM_NOT_FOUND");
                }

                item.UnitPrice = price.UnitPrice;
                item.Currency = price.Currency.Trim().ToUpperInvariant();
                item.DeliveryDays = price.DeliveryDays;
            }

            quotation.UpdatedDate = DateTime.Now;

            await _unitOfWork.SaveChangesAsync();

            return MapToResponse(
                (await _unitOfWork.Quotations.GetWithDetailsByIdAsync(id))!);
        }

        public async Task<QuotationResponse> UpdateStatusAsync(int id,UpdateQuotationStatusRequest request)
        {
            await _unitOfWork.Quotations.ExpireOverdueAsync(Today);

            var quotation = await _unitOfWork.Quotations
                .GetWithDetailsByIdForUpdateAsync(id);

            if (quotation == null)
            {
                throw new NotFoundException(
                    "Quotation not found.",
                    "QUOTATION_NOT_FOUND");
            }

            if (quotation.Status == "Expired")
            {
                throw new BusinessRuleException(
                    "Expired quotation cannot change status.",
                    "QUOTATION_EXPIRED");
            }

            var currentStatus = quotation.Status;
            var targetStatus = request.Status;
            var roleName = _currentUserService.RoleName;

            var isBuyerOrAbove =
                roleName == "Buyer" ||
                roleName == "PurchaseManager" ||
                roleName == "Admin";

            var isPurchaseManagerOrAbove =
                roleName == "PurchaseManager" ||
                roleName == "Admin";

            var isBuyerOrPurchaseManager =
                roleName == "Buyer" ||
                roleName == "PurchaseManager" ||
                roleName == "Admin";

            // Check role for the requested transition.
            if (targetStatus == "Sent" && currentStatus == "Draft")
            {
                if (!isBuyerOrAbove)
                {
                    throw new ForbiddenException(
                        "You do not have permission to send this quotation.",
                        "FORBIDDEN_STATUS_TRANSITION");
                }
            }
            else if (targetStatus == "QuoteReceived" && currentStatus == "Sent")
            {
                if (!isBuyerOrAbove)
                {
                    throw new ForbiddenException(
                        "You do not have permission to receive quotation prices.",
                        "FORBIDDEN_STATUS_TRANSITION");
                }

                EnsureFullyPriced(quotation);
            }
            else if (targetStatus == "Approved" && currentStatus == "QuoteReceived")
            {
                if (!isPurchaseManagerOrAbove)
                {
                    throw new ForbiddenException(
                        "Only PurchaseManager or Admin can approve a quotation.",
                        "FORBIDDEN_STATUS_TRANSITION");
                }
            }
            else if (targetStatus == "Rejected")
            {
                if (!isBuyerOrPurchaseManager)
                {
                    throw new ForbiddenException(
                        "You do not have permission to reject this quotation.",
                        "FORBIDDEN_STATUS_TRANSITION");
                }

                if (currentStatus == "Converted" || currentStatus == "Rejected")
                {
                    throw new BusinessRuleException(
                        $"Cannot change status from {currentStatus} to Rejected.",
                        "INVALID_STATUS_TRANSITION");
                }
            }
            else
            {
                throw new BusinessRuleException(
                    $"Cannot change status from {currentStatus} to {targetStatus}.",
                    "INVALID_STATUS_TRANSITION");
            }

            quotation.Status = targetStatus;
            quotation.UpdatedDate = DateTime.Now;

            _unitOfWork.StatusHistories.Add(
                DocumentTypes.Quotation, quotation.Id, currentStatus, targetStatus, _currentUserService.UserId);

            await _unitOfWork.SaveChangesAsync();

            var updatedQuotation = await _unitOfWork.Quotations
                .GetWithDetailsByIdAsync(id);

            if (updatedQuotation == null)
            {
                throw new NotFoundException(
                    "Quotation not found after update.",
                    "QUOTATION_NOT_FOUND");
            }

            return MapToResponse(updatedQuotation);
        }

        private static void EnsureFullyPriced(Quotation quotation)
        {
            if (quotation.QuotationItems.Any(item => !item.UnitPrice.HasValue))
            {
                throw new BusinessRuleException(
                    "All quotation items must have a unit price.",
                    "QUOTATION_ITEM_PRICE_MISSING");
            }

            if (quotation.QuotationItems.Any(item =>
                item.DeliveryDays == null || item.DeliveryDays <= 0))
            {
                throw new BusinessRuleException(
                    "All quotation items must have valid delivery days greater than zero.",
                    "QUOTATION_DELIVERY_DAYS_INVALID");
            }
        }

        public async Task<QuotationCompareResponse> CompareAsync(int materialId,DateTime? from,DateTime? to)
        {
            var material = await _unitOfWork.Materials.GetByIdAsync(materialId);

            if (material == null)
            {
                throw new NotFoundException(
                    "Material not found.",
                    "MATERIAL_NOT_FOUND");
            }

            // API nhận ngày cuối cùng inclusive.
            // Repository dùng to exclusive, nên chuyển sang đầu ngày kế tiếp.
            DateTime? fromDate = from?.Date;
            DateTime? toDateExclusive = to?.Date.AddDays(1);

            var quotations = await _unitOfWork.Quotations
                .GetForCompareAsync(
                    materialId,
                    fromDate,
                    toDateExclusive);

            var today = DateOnly.FromDateTime(DateTime.Today);

            var compareItems = quotations
                .SelectMany(quotation =>
                    quotation.QuotationItems
                        .Where(item => item.MaterialId == materialId)
                        .Select(item =>
                        {
                            decimal? unitPriceVND = null;

                            if (item.UnitPrice.HasValue &&
                                string.Equals(
                                    item.Currency,
                                    "VND",
                                    StringComparison.OrdinalIgnoreCase))
                            {
                                unitPriceVND = item.UnitPrice.Value;
                            }

                            var status = quotation.Status;

                            // Giữ nguyên trạng thái Converted/Rejected.
                            // Các quotation khác hết hạn thì hiển thị Expired.
                            if (status != "Converted" &&
                                status != "Rejected" &&
                                quotation.ValidUntilDate < today)
                            {
                                status = "Expired";
                            }

                            return new QuotationCompareItemResponse
                            {
                                SupplierId = quotation.SupplierId,
                                SupplierName = quotation.Supplier?.Name
                                    ?? string.Empty,

                                UnitPrice = item.UnitPrice,
                                Currency = item.Currency,
                                UnitPriceVND = unitPriceVND,

                                DeliveryDays = item.DeliveryDays,
                                IsLowest = false,

                                QuotationId = quotation.Id,
                                ValidUntilDate = quotation.ValidUntilDate,
                                Status = status
                            };
                        }))
                .ToList();

            var lowestPriceVND = compareItems
                .Where(item => item.UnitPriceVND.HasValue)
                .Select(item => item.UnitPriceVND!.Value)
                .DefaultIfEmpty()
                .Min();

            var hasComparablePrice = compareItems
                .Any(item => item.UnitPriceVND.HasValue);

            if (hasComparablePrice)
            {
                foreach (var item in compareItems)
                {
                    item.IsLowest =
                        item.UnitPriceVND.HasValue &&
                        item.UnitPriceVND.Value == lowestPriceVND;
                }
            }

            return new QuotationCompareResponse
            {
                MaterialId = materialId,
                MaterialName = material.Name,
                Quotations = compareItems
            };
        }

        public async Task<int> ConvertToPurchaseOrderAsync(int id)
        {
            var roleName = _currentUserService.RoleName;

            if (roleName != "PurchaseManager" &&
                roleName != "Admin")
            {
                throw new ForbiddenException(
                    "Only PurchaseManager or Admin can convert a quotation to a purchase order.",
                    "FORBIDDEN_CONVERT_QUOTATION");
            }

            await _unitOfWork.Quotations.ExpireOverdueAsync(Today);

            var quotation = await _unitOfWork.Quotations
                .GetWithDetailsByIdForUpdateAsync(id);

            if (quotation == null)
            {
                throw new NotFoundException(
                    "Quotation not found.",
                    "QUOTATION_NOT_FOUND");
            }

            if (quotation.Status == "Expired")
            {
                throw new BusinessRuleException(
                    "Quotation has expired and cannot be converted.",
                    "QUOTATION_EXPIRED");
            }

            if (quotation.Status != "Approved")
            {
                throw new BusinessRuleException(
                    "Only approved quotations can be converted to a purchase order.",
                    "QUOTATION_NOT_APPROVED");
            }

            if (quotation.QuotationItems == null || !quotation.QuotationItems.Any())
            {
                throw new BusinessRuleException(
                    "Quotation must contain at least one item.",
                    "QUOTATION_EMPTY");
            }

            EnsureFullyPriced(quotation);

            // Nhà cung cấp hoặc vật tư có thể đã bị ngừng sau khi báo giá được duyệt.
            await ProcurementGuard.GetUsableSupplierAsync(_unitOfWork, quotation.SupplierId);

            await ProcurementGuard.EnsureMaterialsActiveAsync(
                _unitOfWork, quotation.QuotationItems.Select(x => x.MaterialId));

            var currencies = quotation.QuotationItems
                .Select(item => item.Currency)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (currencies.Count != 1)
            {
                throw new BusinessRuleException(
                    "All quotation items must use the same currency.",
                    "QUOTATION_MIXED_CURRENCY");
            }

            if (!string.Equals(
                currencies[0],
                "VND",
                StringComparison.OrdinalIgnoreCase))
            {
                throw new BusinessRuleException(
                    "Only VND quotations can be converted to a purchase order.",
                    "QUOTATION_CURRENCY_NOT_SUPPORTED");
            }

            if (!_currentUserService.UserId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "Current user is not available.");
            }

            var now = DateTime.Now;

            var orderDate = DateOnly.FromDateTime(now);

            var maxDeliveryDays = quotation.QuotationItems
                .Max(item => item.DeliveryDays!.Value);

            var expectedDeliveryDate = orderDate.AddDays(maxDeliveryDays);

            var userId = _currentUserService.UserId.Value;

            var (totalAmount, totalAmountVnd) = PurchaseOrderAmounts.Calculate(
                quotation.QuotationItems.Select(x => (x.RequestedQty, x.UnitPrice!.Value)),
                exchangeRate: 1m);

            var purchaseOrder = new PurchaseOrder
            {
                SupplierId = quotation.SupplierId,
                QuotationId = quotation.Id,
                CreatedByUserId = userId,

                Status = "Draft",
                OrderDate = orderDate,
                ExpectedDeliveryDate = expectedDeliveryDate,

                Currency = "VND",
                ExchangeRate = 1,

                TotalAmount = totalAmount,
                TotalAmountVnd = totalAmountVnd,

                CreatedDate = now
            };

            foreach (var quotationItem in quotation.QuotationItems)
            {
                var purchaseOrderItem = new PurchaseOrderItem
                {
                    MaterialId = quotationItem.MaterialId,
                    Quantity = quotationItem.RequestedQty,
                    UnitPrice = quotationItem.UnitPrice!.Value,

                    ReceivedQty = 0,
                    RejectedQty = 0,

                    Notes = quotationItem.Notes
                };

                purchaseOrder.PurchaseOrderItems.Add(purchaseOrderItem);
            }

            // Hai request convert cùng lúc: rowversion của báo giá và unique index
            // trên PurchaseOrders.QuotationId bảo đảm chỉ một request thành công.
            return await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                purchaseOrder.Ponumber = await _unitOfWork.DocumentNumbers
                    .NextAsync($"PO-{now:yyyy-MM}-", 3);

                await _unitOfWork.PurchaseOrders.AddAsync(purchaseOrder);

                quotation.Status = "Converted";
                quotation.UpdatedDate = now;

                await _unitOfWork.SaveChangesAsync();

                _unitOfWork.StatusHistories.Add(
                    DocumentTypes.Quotation, quotation.Id, "Approved", "Converted", userId);

                _unitOfWork.StatusHistories.Add(
                    DocumentTypes.PurchaseOrder, purchaseOrder.Id, null, "Draft", userId);

                await _unitOfWork.SaveChangesAsync();

                return purchaseOrder.Id;
            });
        }
    }
}
