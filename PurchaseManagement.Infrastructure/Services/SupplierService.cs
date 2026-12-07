using PurchaseManagement.Shared.DTOs.Supplier;
using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Core.Interfaces.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PurchaseManagement.Shared.Exceptions;

namespace PurchaseManagement.Infrastructure.Services
{
    public class SupplierService : ISupplierService
    {
        private readonly IUnitOfWork _unitOfWork;

        public SupplierService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        public async Task<(IEnumerable<SupplierResponse> Items, int TotalCount)> GetAllAsync(SupplierFilterRequest request)
        {
            if (request.Page < 1)
            {
                request.Page = 1;
            }

            if (request.PageSize < 1)
            {
                request.PageSize = 20;
            }

            if (request.PageSize > 100)
            {
                request.PageSize = 100;
            }

            if (request.SortDirection != "asc" &&
                request.SortDirection != "desc")
            {
                request.SortDirection = "asc";
            }

            var result = await _unitOfWork.Suppliers.GetFilteredAsync(
                request.Keyword,
                request.Country,
                request.Status,
                request.Page,
                request.PageSize,
                request.SortBy,
                request.SortDirection);

            var items = result.Items.Select(s => new SupplierResponse
            {
                Id = s.Id,
                Code = s.Code,
                Name = s.Name,
                TaxCode = s.TaxCode,
                Country = s.Country,
                Currency = s.Currency,
                PaymentTermDays = s.PaymentTermDays,
                LeadTimeDays = s.LeadTimeDays,
                Status = s.Status,
                Rating = s.Rating,
                Notes = s.Notes,
                IsActive = s.IsActive,
                CreatedDate = s.CreatedDate,
                UpdatedDate = s.UpdatedDate
            });

            return (items, result.TotalCount);
        }

        public async Task<SupplierResponse?> GetByIdAsync(int id)
        {
            var supplier = await _unitOfWork.Suppliers.GetDetailByIdAsync(id);

            if (supplier == null)
            {
                throw new NotFoundException("Supplier not found.","SUPPLIER_NOT_FOUND");
            }

            return new SupplierResponse
            {
                Id = supplier.Id,
                Code = supplier.Code,
                Name = supplier.Name,
                TaxCode = supplier.TaxCode,
                Country = supplier.Country,
                Currency = supplier.Currency,
                PaymentTermDays = supplier.PaymentTermDays,
                LeadTimeDays = supplier.LeadTimeDays,
                Status = supplier.Status,
                Rating = supplier.Rating,
                Notes = supplier.Notes,
                IsActive = supplier.IsActive,
                CreatedDate = supplier.CreatedDate,
                UpdatedDate = supplier.UpdatedDate,

                Contacts = supplier.SupplierContacts
                    .Select(c => new SupplierContactResponse
                    {
                        Id = c.Id,
                        ContactName = c.ContactName,
                        Position = c.Position,
                        Email = c.Email,
                        Phone = c.Phone,
                        IsPrimary = c.IsPrimary
                    })
                    .ToList(),

                LatestKPI = supplier.SupplierKpis
                .OrderByDescending(k => k.YearMonth)
                .Select(k => new SupplierKpiResponse
                {
                    SupplierId = k.SupplierId,
                    SupplierCode = supplier.Code,
                    SupplierName = supplier.Name,
                    YearMonth = k.YearMonth,
                    TotalOrders = k.TotalOrders,
                    OnTimeDeliveries = k.OnTimeDeliveries,
                    OnTimeRate = k.OnTimeRate,
                    QcpassRate = k.QcpassRate,
                    QuantityAccuracy = k.QuantityAccuracy,
                    AvgLeadTimeDays = k.AvgLeadTimeDays,
                    Score = k.Score,
                    WarningLevel = k.Score < 40
                        ? "red"
                        : k.Score < 60
                            ? "yellow"
                            : "none",
                    SuggestBlacklist = k.Score < 40,
                    HasData = true,
                    CalculatedDate = k.CalculatedDate
                })
                .FirstOrDefault()
            };
        }

        public async Task<SupplierResponse> CreateAsync(CreateSupplierRequest request)
        {
            if (!string.IsNullOrWhiteSpace(request.TaxCode))
            {
                var existingSupplier = await _unitOfWork.Suppliers.GetByTaxCodeAsync(request.TaxCode);

                if (existingSupplier != null)
                {
                    throw new ConflictException("Tax code already exists.","SUPPLIER_TAXCODE_EXISTS");
                }
            }

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                var supplier = new Supplier
                {
                    Code = await GenerateSupplierCodeAsync(),

                    Name = request.Name,
                    TaxCode = request.TaxCode,
                    Country = request.Country,
                    Currency = request.Currency,
                    PaymentTermDays = request.PaymentTermDays,
                    LeadTimeDays = request.LeadTimeDays,
                    Rating = request.Rating,
                    Notes = request.Notes,

                    Status = "Active",
                    IsActive = true,
                    CreatedDate = DateTime.Now
                };

                await _unitOfWork.Suppliers.AddAsync(supplier);
                await _unitOfWork.SaveChangesAsync();

                await _unitOfWork.CommitTransactionAsync();

                return new SupplierResponse
                {
                    Id = supplier.Id,
                    Code = supplier.Code,
                    Name = supplier.Name,
                    TaxCode = supplier.TaxCode,
                    Country = supplier.Country,
                    Currency = supplier.Currency,
                    PaymentTermDays = supplier.PaymentTermDays,
                    LeadTimeDays = supplier.LeadTimeDays,
                    Status = supplier.Status,
                    Rating = supplier.Rating,
                    Notes = supplier.Notes,
                    IsActive = supplier.IsActive,
                    CreatedDate = supplier.CreatedDate,
                    UpdatedDate = supplier.UpdatedDate
                };
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task UpdateAsync(int id, UpdateSupplierRequest request)
        {
            var supplier = await _unitOfWork.Suppliers.GetByIdAsync(id);

            if (supplier == null)
            {
                throw new NotFoundException("Supplier not found.","SUPPLIER_NOT_FOUND");
            }

            if (!string.IsNullOrWhiteSpace(request.TaxCode))
            {
                var existingSupplier =
                    await _unitOfWork.Suppliers.GetByTaxCodeAsync(request.TaxCode);

                if (existingSupplier != null && existingSupplier.Id != id)
                {
                    throw new ConflictException("Tax code already exists.", "SUPPLIER_TAXCODE_EXISTS");
                }
            }

            supplier.Name = request.Name;
            supplier.TaxCode = request.TaxCode;
            supplier.Country = request.Country;
            supplier.Currency = request.Currency;
            supplier.PaymentTermDays = request.PaymentTermDays;
            supplier.LeadTimeDays = request.LeadTimeDays;
            supplier.Rating = request.Rating;
            supplier.Notes = request.Notes;
            supplier.UpdatedDate = DateTime.Now;

            _unitOfWork.Suppliers.Update(supplier);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var supplier = await _unitOfWork.Suppliers.GetByIdAsync(id);

            if (supplier == null)
            {
                throw new NotFoundException("Supplier not found.", "SUPPLIER_NOT_FOUND");
            }

            var hasActivePO = await _unitOfWork.Suppliers
                .HasActivePurchaseOrdersAsync(id);

            if (hasActivePO)
            {
                throw new ConflictException("Supplier has active purchase orders.","SUPPLIER_HAS_ACTIVE_PO");
            }

            supplier.IsActive = false;

            _unitOfWork.Suppliers.Update(supplier);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<IEnumerable<SupplierMaterialResponse>> GetSupplierMaterialsAsync(int supplierId)
        {
            var supplier = await _unitOfWork.Suppliers.GetByIdAsync(supplierId);

            if (supplier == null)
            {
                throw new NotFoundException(
                    "Supplier not found.",
                    "SUPPLIER_NOT_FOUND");
            }

            var supplierMaterials =
                await _unitOfWork.Suppliers.GetSupplierMaterialsAsync(supplierId);

            return supplierMaterials.Select(x => new SupplierMaterialResponse
            {
                MaterialId = x.MaterialId,
                MaterialCode = x.Material.Code,
                MaterialName = x.Material.Name,
                Unit = x.Material.Unit,
                UnitPrice = x.UnitPrice,
                Currency = x.Currency,
                LeadTimeDays = x.LeadTimeDays
            });
        }

        public async Task<SupplierMaterialResponse> AddSupplierMaterialAsync(int supplierId,CreateSupplierMaterialRequest request)
        {
            var supplier = await _unitOfWork.Suppliers.GetByIdAsync(supplierId);

            if (supplier == null)
            {
                throw new NotFoundException(
                    "Supplier not found.",
                    "SUPPLIER_NOT_FOUND");
            }

            var material = await _unitOfWork.Materials.GetByIdAsync(request.MaterialId);

            if (material == null)
            {
                throw new NotFoundException(
                    "Material not found.",
                    "MATERIAL_NOT_FOUND");
            }

            var exists = await _unitOfWork.Suppliers
                .SupplierMaterialExistsAsync(
                    supplierId,
                    request.MaterialId);

            if (exists)
            {
                throw new ConflictException(
                    "Supplier material already exists.",
                    "SUPPLIER_MATERIAL_EXISTS");
            }

            var supplierMaterial = new SupplierMaterial
            {
                SupplierId = supplierId,
                MaterialId = request.MaterialId,
                UnitPrice = request.UnitPrice,
                Currency = request.Currency,
                LeadTimeDays = request.LeadTimeDays,
                CreatedDate = DateTime.Now
            };

            await _unitOfWork.Suppliers.AddSupplierMaterialAsync(supplierMaterial);

            await _unitOfWork.SaveChangesAsync();

            return new SupplierMaterialResponse
            {
                MaterialId = material.Id,
                MaterialCode = material.Code,
                MaterialName = material.Name,
                Unit = material.Unit,
                UnitPrice = supplierMaterial.UnitPrice,
                Currency = supplierMaterial.Currency,
                LeadTimeDays = supplierMaterial.LeadTimeDays
            };
        }
        public async Task DeleteSupplierMaterialAsync(int supplierId,int materialId)
        {
            var supplier = await _unitOfWork.Suppliers.GetByIdAsync(supplierId);

            if (supplier == null)
            {
                throw new NotFoundException(
                    "Supplier not found.",
                    "SUPPLIER_NOT_FOUND");
            }

            var supplierMaterial = await _unitOfWork.Suppliers
                .GetSupplierMaterialsAsync(supplierId);

            var item = supplierMaterial
                .FirstOrDefault(x => x.MaterialId == materialId);

            if (item == null)
            {
                throw new NotFoundException(
                    "Supplier material not found.",
                    "SUPPLIER_MATERIAL_NOT_FOUND");
            }

            var isInUse = await _unitOfWork.Suppliers
                .IsSupplierMaterialInUseAsync(
                    supplierId,
                    materialId);

            if (isInUse)
            {
                throw new ConflictException(
                    "Supplier material is being used in quotation or purchase order.",
                    "SUPPLIER_MATERIAL_IN_USE");
            }

            _unitOfWork.Suppliers.DeleteSupplierMaterial(item);

            await _unitOfWork.SaveChangesAsync();
        }
        public async Task<IEnumerable<SupplierKpiResponse>> GetSupplierKpisAsync(int supplierId)
        {
            var supplier = await _unitOfWork.Suppliers.GetByIdAsync(supplierId);

            if (supplier == null)
            {
                throw new NotFoundException(
                    "Supplier not found.",
                    "SUPPLIER_NOT_FOUND");
            }

            var kpis = await _unitOfWork.Suppliers
                .GetSupplierKpisAsync(supplierId);

            return kpis.Select(k => new SupplierKpiResponse
            {
                SupplierId = k.SupplierId,
                SupplierCode = supplier.Code,
                SupplierName = supplier.Name,
                YearMonth = k.YearMonth,
                TotalOrders = k.TotalOrders,
                OnTimeDeliveries = k.OnTimeDeliveries,
                OnTimeRate = k.OnTimeRate,
                QcpassRate = k.QcpassRate,
                QuantityAccuracy = k.QuantityAccuracy,
                AvgLeadTimeDays = k.AvgLeadTimeDays,
                Score = k.Score,
                WarningLevel = k.Score < 40
                    ? "red"
                    : k.Score < 60
                        ? "yellow"
                        : "none",
                SuggestBlacklist = k.Score < 40,
                HasData = true,
                CalculatedDate = k.CalculatedDate
            });
        }

        public async Task<(IEnumerable<PurchaseOrderSummaryResponse> Items,int TotalCount,decimal TotalAmount)> GetSupplierPurchaseOrdersAsync(int supplierId,SupplierPurchaseOrderFilterRequest request)
        {
            var supplier = await _unitOfWork.Suppliers.GetByIdAsync(supplierId);

            if (supplier == null)
            {
                throw new NotFoundException(
                    "Supplier not found.",
                    "SUPPLIER_NOT_FOUND");
            }

            var result = await _unitOfWork.Suppliers
                .GetSupplierPurchaseOrdersAsync(
                    supplierId,
                    request.Page,
                    request.PageSize,
                    request.Status);

            var items = result.Items.Select(po => new PurchaseOrderSummaryResponse
            {
                PONumber = po.Ponumber,
                Status = po.Status,
                TotalAmountVND = po.TotalAmountVnd,
                OrderDate = po.OrderDate
            });

            return (
                items,
                result.TotalCount,
                result.TotalAmount
            );
        }

        private async Task<string> GenerateSupplierCodeAsync()
        {
            var now = DateTime.Now;
            var prefix = $"SUP-{now:yyyyMM}-";

            var lastCode =
                await _unitOfWork.Suppliers.GetLastSupplierCodeAsync(prefix);

            int sequence = 1;

            if (!string.IsNullOrEmpty(lastCode))
            {
                var number = lastCode.Substring(prefix.Length);

                if (int.TryParse(number, out int lastNumber))
                {
                    sequence = lastNumber + 1;
                }
            }

            return $"{prefix}{sequence:D6}";
        }

        private static void ValidateYearMonth(string yearMonth, string parameterName)
        {
            if (!DateTime.TryParseExact(
                yearMonth,
                "yyyy-MM",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out _))
            {
                throw new BusinessRuleException(
                    $"{parameterName} must use yyyy-MM format.",
                    "INVALID_YEAR_MONTH");
            }
        }

        private static SupplierKpiResponse MapSupplierKpi(SupplierKpi kpi)
        {
            string warningLevel = "none";
            bool suggestBlacklist = false;

            if (kpi.Score < 40)
            {
                warningLevel = "red";
                suggestBlacklist = true;
            }
            else if (kpi.Score < 60)
            {
                warningLevel = "yellow";
            }

            return new SupplierKpiResponse
            {
                SupplierId = kpi.SupplierId,
                SupplierCode = kpi.Supplier.Code,
                SupplierName = kpi.Supplier.Name,
                YearMonth = kpi.YearMonth,
                TotalOrders = kpi.TotalOrders,
                OnTimeDeliveries = kpi.OnTimeDeliveries,
                OnTimeRate = kpi.OnTimeRate,
                QcpassRate = kpi.QcpassRate,
                QuantityAccuracy = kpi.QuantityAccuracy,
                AvgLeadTimeDays = kpi.AvgLeadTimeDays,
                Score = kpi.Score,
                WarningLevel = warningLevel,
                SuggestBlacklist = suggestBlacklist,
                HasData = true,
                CalculatedDate = kpi.CalculatedDate
            };
        }

        public async Task<IEnumerable<SupplierKpiResponse>> GetSupplierKpisByMonthAsync(
            string yearMonth)
        {
            ValidateYearMonth(yearMonth, nameof(yearMonth));

            var kpis = await _unitOfWork.Suppliers
                .GetSupplierKpisByMonthAsync(yearMonth);

            return kpis.Select(MapSupplierKpi);
        }

        public async Task<IEnumerable<SupplierKpiResponse>> GetSupplierKpisByDateRangeAsync(
            int supplierId,
            string? from,
            string? to)
        {
            if (!string.IsNullOrWhiteSpace(from))
            {
                ValidateYearMonth(from, nameof(from));
            }

            if (!string.IsNullOrWhiteSpace(to))
            {
                ValidateYearMonth(to, nameof(to));
            }

            if (!string.IsNullOrWhiteSpace(from) &&
                !string.IsNullOrWhiteSpace(to) &&
                string.CompareOrdinal(from, to) > 0)
            {
                throw new BusinessRuleException(
                    "'from' must be less than or equal to 'to'.",
                    "INVALID_DATE_RANGE");
            }

            var supplier = await _unitOfWork.Suppliers.GetByIdAsync(supplierId);

            if (supplier == null)
            {
                throw new NotFoundException(
                    "Supplier not found.",
                    "SUPPLIER_NOT_FOUND");
            }

            var kpis = await _unitOfWork.Suppliers
                .GetSupplierKpisByDateRangeAsync(supplierId, from, to);

            return kpis.Select(MapSupplierKpi);
        }

        public async Task<IEnumerable<SupplierKpiResponse>> CalculateSupplierKpisAsync(
            string yearMonth)
        {
            ValidateYearMonth(yearMonth, nameof(yearMonth));

            var calculatedKpis = await _unitOfWork.Suppliers
                .CalculateSupplierKpisAsync(yearMonth);

            var kpiBySupplier = calculatedKpis
                .ToDictionary(x => x.SupplierId);

            var suppliers = await _unitOfWork.Suppliers.GetAllAsync();

            var results = new List<SupplierKpiResponse>();

            foreach (var supplier in suppliers)
            {
                if (kpiBySupplier.TryGetValue(supplier.Id, out var kpi))
                {
                    results.Add(MapSupplierKpi(kpi));
                }
                else
                {
                    results.Add(new SupplierKpiResponse
                    {
                        SupplierId = supplier.Id,
                        SupplierCode = supplier.Code,
                        SupplierName = supplier.Name,
                        YearMonth = yearMonth,
                        HasData = false,
                        WarningLevel = "NoData",
                        SuggestBlacklist = false,
                        CalculatedDate = DateTime.UtcNow
                    });
                }
            }

            return results
                .OrderBy(x => x.HasData ? 0 : 1)
                .ThenByDescending(x => x.Score)
                .ThenBy(x => x.SupplierName)
                .ToList();
        }
    }
}
