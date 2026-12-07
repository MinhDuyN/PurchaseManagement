using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Core.Interfaces;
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

        public async Task<List<QuotationResponse>> GetAllAsync(QuotationFilterRequest filter)
        {
            DateTime? fromDate = filter.FromDate?
                .ToDateTime(TimeOnly.MinValue);

            DateTime? toDateExclusive = filter.ToDate?
                .AddDays(1)
                .ToDateTime(TimeOnly.MinValue);

            var quotations = await _unitOfWork.Quotations
                .GetFilteredWithDetailsAsync(
                    filter.Status,
                    filter.SupplierId,
                    fromDate,
                    toDateExclusive);

            var hasChanges = false;

            foreach (var quotation in quotations)
            {
                if (MarkExpiredIfNeeded(quotation))
                {
                    _unitOfWork.Quotations.Update(quotation);
                    hasChanges = true;
                }
            }

            if (hasChanges)
            {
                await _unitOfWork.SaveChangesAsync();
            }

            return quotations
                .Select(MapToResponse)
                .ToList();
        }

        public async Task<QuotationResponse> GetByIdAsync(int id)
        {
            var quotation = await _unitOfWork.Quotations
                .GetWithDetailsByIdAsync(id);

            if (quotation == null)
            {
                throw new NotFoundException(
                    "Quotation not found.",
                    "QUOTATION_NOT_FOUND");
            }

            if (MarkExpiredIfNeeded(quotation))
            {
                _unitOfWork.Quotations.Update(quotation);
                await _unitOfWork.SaveChangesAsync();
            }

            return MapToResponse(quotation);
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

            var supplier = await _unitOfWork.Suppliers
                .GetByIdAsync(request.SupplierId);

            if (supplier == null)
            {
                throw new NotFoundException(
                    "Supplier not found.",
                    "SUPPLIER_NOT_FOUND");
            }

            if (!supplier.IsActive)
            {
                throw new ConflictException(
                    "Supplier is inactive.",
                    "SUPPLIER_INACTIVE");
            }

            if (supplier.Status == "Blacklisted")
            {
                throw new ConflictException(
                    "Supplier is blacklisted.",
                    "SUPPLIER_BLACKLISTED");
            }

            foreach (var item in request.Items)
            {
                var material = await _unitOfWork.Materials
                    .GetByIdAsync(item.MaterialId);

                if (material == null)
                {
                    throw new NotFoundException(
                        $"Material with id {item.MaterialId} not found.",
                        "MATERIAL_NOT_FOUND");
                }
            }

            var quotationNumber = await GenerateQuotationNumberAsync();

            await _unitOfWork.BeginTransactionAsync();

            try
            {
                var quotation = new Quotation
                {
                    QuotationNumber = quotationNumber,
                    SupplierId = request.SupplierId,
                    CreatedByUserId = _currentUserService.UserId.Value,
                    Status = "Draft",
                    ValidUntilDate = request.ValidUntilDate,
                    Notes = request.Notes,
                    CreatedDate = DateTime.Now
                };

                await _unitOfWork.Quotations.AddAsync(quotation);

                foreach (var item in request.Items)
                {
                    var quotationItem = new QuotationItem
                    {
                        MaterialId = item.MaterialId,
                        RequestedQty = item.RequestedQty,
                        UnitPrice = item.UnitPrice,
                        Currency = item.Currency,
                        DeliveryDays = item.DeliveryDays,
                        Notes = item.Notes
                    };

                    quotation.QuotationItems.Add(quotationItem);
                }

                await _unitOfWork.SaveChangesAsync();

                await _unitOfWork.CommitTransactionAsync();

                return new QuotationResponse
                {
                    Id = quotation.Id,
                    QuotationNumber = quotation.QuotationNumber,
                    SupplierId = quotation.SupplierId,
                    SupplierCode = supplier.Code,
                    SupplierName = supplier.Name,
                    CreatedByUserId = quotation.CreatedByUserId,
                    Status = quotation.Status,
                    ValidUntilDate = quotation.ValidUntilDate,
                    Notes = quotation.Notes,
                    CreatedDate = quotation.CreatedDate,
                    UpdatedDate = quotation.UpdatedDate,

                    Items = request.Items.Select(item => new QuotationItemResponse
                    {
                        MaterialId = item.MaterialId,
                        RequestedQty = item.RequestedQty,
                        UnitPrice = item.UnitPrice,
                        Currency = item.Currency,
                        DeliveryDays = item.DeliveryDays,
                        Notes = item.Notes
                    }).ToList()
                };
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task<QuotationResponse> UpdateStatusAsync(int id,UpdateQuotationStatusRequest request)
        {
            var quotation = await _unitOfWork.Quotations.GetByIdAsync(id);

            if (quotation == null)
            {
                throw new NotFoundException(
                    "Quotation not found.",
                    "QUOTATION_NOT_FOUND");
            }

            if (MarkExpiredIfNeeded(quotation))
            {
                _unitOfWork.Quotations.Update(quotation);
                await _unitOfWork.SaveChangesAsync();

                throw new BusinessRuleException(
                    "Quotation has expired and cannot change status.",
                    "QUOTATION_EXPIRED");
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

            _unitOfWork.Quotations.Update(quotation);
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

        private static bool MarkExpiredIfNeeded(Quotation quotation)
        {
            var isFinalStatus =
                quotation.Status == "Converted" ||
                quotation.Status == "Rejected" ||
                quotation.Status == "Expired";

            if (isFinalStatus)
            {
                return false;
            }

            if (quotation.ValidUntilDate >= DateOnly.FromDateTime(DateTime.Today))
            {
                return false;
            }

            quotation.Status = "Expired";
            quotation.UpdatedDate = DateTime.Now;

            return true;
        }

        private async Task<string> GenerateQuotationNumberAsync()
        {
            var now = DateTime.Now;
            var prefix = $"RFQ-{now:yyyy-MM}-";

            var lastQuotation = await _unitOfWork.Quotations.GetLastQuotationNumberAsync(prefix);

            var sequence = 1;

            if (!string.IsNullOrEmpty(lastQuotation))
            {
                var number = lastQuotation.Substring(prefix.Length);

                if (int.TryParse(number, out var lastNumber))
                {
                    sequence = lastNumber + 1;
                }
            }

            return $"{prefix}{sequence:D6}";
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

            var quotation = await _unitOfWork.Quotations
                .GetWithDetailsByIdForUpdateAsync(id);

            if (quotation == null)
            {
                throw new NotFoundException(
                    "Quotation not found.",
                    "QUOTATION_NOT_FOUND");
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

            var poNumber = await GeneratePONumberAsync(now);

            var totalAmount = quotation.QuotationItems.Sum(item =>
                item.RequestedQty * item.UnitPrice!.Value);

            var purchaseOrder = new PurchaseOrder
            {
                Ponumber = poNumber,
                SupplierId = quotation.SupplierId,
                QuotationId = quotation.Id,
                CreatedByUserId = _currentUserService.UserId.Value,

                Status = "Draft",
                OrderDate = orderDate,
                ExpectedDeliveryDate = expectedDeliveryDate,

                Currency = "VND",
                ExchangeRate = 1,

                TotalAmount = totalAmount,
                TotalAmountVnd = totalAmount,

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

            await _unitOfWork.BeginTransactionAsync();

            try
            {
                await _unitOfWork.PurchaseOrders.AddAsync(purchaseOrder);

                quotation.Status = "Converted";

                _unitOfWork.Quotations.Update(quotation);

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
    }
}
