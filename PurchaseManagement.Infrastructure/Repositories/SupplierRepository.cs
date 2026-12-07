using Microsoft.EntityFrameworkCore;
using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Infrastructure.Data;

namespace PurchaseManagement.Infrastructure.Repositories;

public class SupplierRepository
    : Repository<Supplier>,
      ISupplierRepository
{
    public SupplierRepository(
        PurchaseManagementDBContext context)
        : base(context)
    {
    }

    public async Task<Supplier?> GetByTaxCodeAsync(string taxCode)
    {
        return await _context.Suppliers
            .FirstOrDefaultAsync(x => x.TaxCode == taxCode);
    }

    public async Task<bool> HasActivePurchaseOrdersAsync(int supplierId)
    {
        return await _context.PurchaseOrders
            .AnyAsync(po =>
                po.SupplierId == supplierId &&
                (po.Status == "Draft" ||
                 po.Status == "Submitted" ||
                 po.Status == "Approved" ||
                 po.Status == "Ordered"));
    }

    public async Task<Supplier?> GetDetailByIdAsync(int id)
    {
        return await _context.Suppliers
            .Include(x => x.SupplierContacts)
            .Include(x => x.SupplierKpis)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<(IEnumerable<Supplier> Items, int TotalCount)> GetFilteredAsync(
    string? keyword,
    string? country,
    string? status,
    int page,
    int pageSize,
    string? sortBy,
    string sortDirection)
    {
        var query = _context.Suppliers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(x =>
                x.Code.Contains(keyword) ||
                x.Name.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(country))
        {
            query = query.Where(x => x.Country == country);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x => x.Status == status);
        }

        var totalCount = await query.CountAsync();

        query = sortBy?.ToLower() switch
        {
            "name" => sortDirection.ToLower() == "desc"
                ? query.OrderByDescending(x => x.Name)
                : query.OrderBy(x => x.Name),

            "country" => sortDirection.ToLower() == "desc"
                ? query.OrderByDescending(x => x.Country)
                : query.OrderBy(x => x.Country),

            "status" => sortDirection.ToLower() == "desc"
                ? query.OrderByDescending(x => x.Status)
                : query.OrderBy(x => x.Status),

            _ => sortDirection.ToLower() == "desc"
                ? query.OrderByDescending(x => x.Code)
                : query.OrderBy(x => x.Code)
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<string?> GetLastSupplierCodeAsync(string prefix)
    {
        return await _context.Suppliers
            .FromSqlInterpolated($@"
            SELECT TOP 1 *
            FROM Suppliers WITH (UPDLOCK, HOLDLOCK)
            WHERE Code LIKE {prefix + "%"}
            ORDER BY Code DESC")
            .Select(x => x.Code)
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<SupplierMaterial>> GetSupplierMaterialsAsync(int supplierId)
    {
        return await _context.SupplierMaterials
            .AsNoTracking()
            .Include(x => x.Material)
            .Where(x => x.SupplierId == supplierId)
            .OrderBy(x => x.Material.Code)
            .ToListAsync();
    }

    public async Task<bool> SupplierMaterialExistsAsync(int supplierId,int materialId)
    {
        return await _context.SupplierMaterials
            .AnyAsync(x =>
                x.SupplierId == supplierId &&
                x.MaterialId == materialId);
    }
    public async Task AddSupplierMaterialAsync(SupplierMaterial supplierMaterial)
    {
        await _context.SupplierMaterials.AddAsync(supplierMaterial);
    }
    public async Task<bool> IsSupplierMaterialInUseAsync(int supplierId,int materialId)
    {
        var usedInQuotation = await _context.QuotationItems
            .AnyAsync(x =>
                x.Quotation.SupplierId == supplierId &&
                x.MaterialId == materialId);

        if (usedInQuotation)
        {
            return true;
        }

        var usedInPurchaseOrder = await _context.PurchaseOrderItems
            .AnyAsync(x =>
                x.PurchaseOrder.SupplierId == supplierId &&
                x.MaterialId == materialId);

        return usedInPurchaseOrder;
    }
    public void DeleteSupplierMaterial(SupplierMaterial supplierMaterial)
    {
        _context.SupplierMaterials.Remove(supplierMaterial);
    }
    public async Task<IEnumerable<SupplierKpi>> GetSupplierKpisAsync(int supplierId)
    {
        return await _context.SupplierKpis
            .AsNoTracking()
            .Include(x => x.Supplier)
            .Where(x => x.SupplierId == supplierId)
            .OrderByDescending(x => x.YearMonth)
            .ToListAsync();
    }
    public async Task<(IEnumerable<PurchaseOrder> Items,int TotalCount,decimal TotalAmount)> GetSupplierPurchaseOrdersAsync(int supplierId,int page,int pageSize,string? status)
    {
        var query = _context.PurchaseOrders
            .AsNoTracking()
            .Where(x => x.SupplierId == supplierId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x => x.Status == status);
        }

        var totalCount = await query.CountAsync();

        var totalAmount = await query
            .Select(x => (decimal?)x.TotalAmountVnd)
            .SumAsync() ?? 0;

        var items = await query
            .OrderByDescending(x => x.OrderDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount, totalAmount);
    }
    public async Task<IEnumerable<SupplierKpi>> GetSupplierKpisByMonthAsync(
    string yearMonth)
    {
        return await _context.SupplierKpis
            .AsNoTracking()
            .Include(x => x.Supplier)
            .Where(x => x.YearMonth == yearMonth)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Supplier.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<SupplierKpi>> GetSupplierKpisByDateRangeAsync(
        int supplierId,
        string? from,
        string? to)
    {
        var query = _context.SupplierKpis
            .AsNoTracking()
            .Include(x => x.Supplier)
            .Where(x => x.SupplierId == supplierId);

        if (!string.IsNullOrWhiteSpace(from))
        {
            query = query.Where(x =>
                string.Compare(x.YearMonth, from) >= 0);
        }

        if (!string.IsNullOrWhiteSpace(to))
        {
            query = query.Where(x =>
                string.Compare(x.YearMonth, to) <= 0);
        }

        return await query
            .OrderByDescending(x => x.YearMonth)
            .ToListAsync();
    }

    public async Task<IEnumerable<SupplierKpi>> CalculateSupplierKpisAsync(
        string yearMonth)
    {
        var completedOrders = await _context.PurchaseOrders
            .AsNoTracking()
            .Where(po =>
                (po.Status == "FullyReceived" ||
                 po.Status == "Closed") &&
                po.GoodsReceipts.Any(gr =>
                    gr.Status == "StockUpdated"))
            .Include(po => po.PurchaseOrderItems)
            .Include(po => po.GoodsReceipts)
                .ThenInclude(gr => gr.GoodsReceiptItems)
                    .ThenInclude(item => item.Qcresult)
            .ToListAsync();

        var kpiGroups = new List<(int SupplierId, int TotalOrders,
            int OnTimeDeliveries, decimal OnTimeRate,
            decimal QcpassRate, decimal QuantityAccuracy,
            decimal AvgLeadTimeDays, decimal Score)>();

        var groupedOrders = completedOrders
            .Select(po =>
            {
                var receipts = po.GoodsReceipts
                    .Where(gr => gr.Status == "StockUpdated")
                    .OrderBy(gr => gr.ReceiptDate)
                    .ToList();

                var finalReceipt = receipts.LastOrDefault();

                return new
                {
                    PurchaseOrder = po,
                    Receipts = receipts,
                    FinalReceipt = finalReceipt
                };
            })
            .Where(x =>
                x.FinalReceipt != null &&
                x.FinalReceipt.ReceiptDate.ToString("yyyy-MM") == yearMonth)
            .GroupBy(x => x.PurchaseOrder.SupplierId);

        foreach (var supplierGroup in groupedOrders)
        {
            var orders = supplierGroup.ToList();

            int totalOrders = orders.Count;

            int onTimeDeliveries = orders.Count(x =>
                x.FinalReceipt!.ReceiptDate <=
                x.PurchaseOrder.ExpectedDeliveryDate);

            decimal onTimeRate =
                totalOrders == 0
                    ? 0
                    : (decimal)onTimeDeliveries / totalOrders * 100;

            decimal totalPassedQty = 0;
            decimal totalSampleQty = 0;

            decimal totalOrderedQty = 0;
            decimal totalQuantityDifference = 0;

            decimal totalLeadTimeDays = 0;

            foreach (var order in orders)
            {
                var po = order.PurchaseOrder;

                totalLeadTimeDays +=
                    order.FinalReceipt!.ReceiptDate.DayNumber -
                    po.OrderDate.DayNumber;

                foreach (var receipt in order.Receipts)
                {
                    foreach (var item in receipt.GoodsReceiptItems)
                    {
                        if (item.Qcresult != null)
                        {
                            totalPassedQty += item.Qcresult.PassedQty;
                            totalSampleQty += item.Qcresult.SampleQty;
                        }
                    }
                }

                foreach (var poItem in po.PurchaseOrderItems)
                {
                    totalOrderedQty += poItem.Quantity;

                    totalQuantityDifference +=
                        Math.Abs(poItem.ReceivedQty - poItem.Quantity);
                }
            }

            decimal qcPassRate =
                totalSampleQty == 0
                    ? 0
                    : totalPassedQty / totalSampleQty * 100;

            decimal quantityAccuracy =
                totalOrderedQty == 0
                    ? 0
                    : Math.Max(
                        0,
                        1 - totalQuantityDifference / totalOrderedQty
                      ) * 100;

            decimal avgLeadTimeDays =
                totalOrders == 0
                    ? 0
                    : totalLeadTimeDays / totalOrders;

            decimal score =
                onTimeRate * 0.40m +
                qcPassRate * 0.35m +
                quantityAccuracy * 0.25m;

            kpiGroups.Add((
                supplierGroup.Key,
                totalOrders,
                onTimeDeliveries,
                Math.Round(onTimeRate, 2),
                Math.Round(qcPassRate, 2),
                Math.Round(quantityAccuracy, 2),
                Math.Round(avgLeadTimeDays, 1),
                Math.Round(score, 2)
            ));
        }

        var existingKpis = await _context.SupplierKpis
            .Where(x => x.YearMonth == yearMonth)
            .ToListAsync();

        var existingBySupplier = existingKpis
            .ToDictionary(x => x.SupplierId);

        // Remove stale KPI records for suppliers
        // that no longer have completed orders in this month.
        var calculatedSupplierIds = kpiGroups
            .Select(x => x.SupplierId)
            .ToHashSet();

        var staleKpis = existingKpis
            .Where(x => !calculatedSupplierIds.Contains(x.SupplierId))
            .ToList();

        if (staleKpis.Any())
        {
            _context.SupplierKpis.RemoveRange(staleKpis);
        }

        foreach (var result in kpiGroups)
        {
            if (existingBySupplier.TryGetValue(
                result.SupplierId,
                out var existing))
            {
                existing.TotalOrders = result.TotalOrders;
                existing.OnTimeDeliveries = result.OnTimeDeliveries;
                existing.OnTimeRate = result.OnTimeRate;
                existing.QcpassRate = result.QcpassRate;
                existing.QuantityAccuracy = result.QuantityAccuracy;
                existing.AvgLeadTimeDays = result.AvgLeadTimeDays;
                existing.Score = result.Score;
                existing.CalculatedDate = DateTime.UtcNow;
            }
            else
            {
                var newKpi = new SupplierKpi
                {
                    SupplierId = result.SupplierId,
                    YearMonth = yearMonth,
                    TotalOrders = result.TotalOrders,
                    OnTimeDeliveries = result.OnTimeDeliveries,
                    OnTimeRate = result.OnTimeRate,
                    QcpassRate = result.QcpassRate,
                    QuantityAccuracy = result.QuantityAccuracy,
                    AvgLeadTimeDays = result.AvgLeadTimeDays,
                    Score = result.Score,
                    CalculatedDate = DateTime.UtcNow
                };

                await _context.SupplierKpis.AddAsync(newKpi);
            }
        }

        await _context.SaveChangesAsync();

        return await GetSupplierKpisByMonthAsync(yearMonth);
    }
}