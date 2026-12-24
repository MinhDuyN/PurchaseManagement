
using Microsoft.EntityFrameworkCore;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Infrastructure.Data;
using PurchaseManagement.Shared.DTOs.Report;

namespace PurchaseManagement.Infrastructure.Services;

public class ReportService : IReportService
{
    private readonly PurchaseManagementDBContext _context;

    private static readonly string[] SpendingStatuses =
    {
        "Submitted",
        "Approved",
        "Ordered",
        "PartialReceived",
        "FullyReceived",
        "Closed"
    };

    public ReportService(PurchaseManagementDBContext context)
    {
        _context = context;
    }

    // 1. Purchase Summary
    public async Task<PurchaseSummaryResponse> GetPurchaseSummaryAsync(
        DateOnly from,
        DateOnly to,
        int? supplierId)
    {
        var query = _context.PurchaseOrders
            .AsNoTracking()
            .Where(po => po.OrderDate >= from && po.OrderDate <= to);

        if (supplierId.HasValue)
        {
            query = query.Where(po => po.SupplierId == supplierId.Value);
        }

        var totalOrders = await query.CountAsync();

        // Đếm đơn thì tính mọi trạng thái, nhưng giá trị mua không gồm Draft và Cancelled.
        var totalAmount = await query
            .Where(po => SpendingStatuses.Contains(po.Status))
            .SumAsync(po => (decimal?)po.TotalAmountVnd) ?? 0m;

        var ordersByStatus = await query
            .GroupBy(po => po.Status)
            .Select(g => new PurchaseOrderStatusSummary
            {
                Status = g.Key,
                TotalOrders = g.Count()
            })
            .OrderBy(x => x.Status)
            .ToListAsync();

        return new PurchaseSummaryResponse
        {
            TotalOrders = totalOrders,
            TotalAmountVnd = totalAmount,
            OrdersByStatus = ordersByStatus
        };
    }

    // 2. Spending by Supplier
    public async Task<IEnumerable<SpendingBySupplierResponse>>
        GetSpendingBySupplierAsync(DateOnly? from, DateOnly? to)
    {
        var query = _context.PurchaseOrders
            .AsNoTracking()
            .Where(po => SpendingStatuses.Contains(po.Status));

        if (from.HasValue)
            query = query.Where(po => po.OrderDate >= from.Value);

        if (to.HasValue)
            query = query.Where(po => po.OrderDate <= to.Value);

        return await query
            .GroupBy(po => new
            {
                po.SupplierId,
                po.Supplier.Code,
                po.Supplier.Name
            })
            .Select(g => new SpendingBySupplierResponse
            {
                SupplierId = g.Key.SupplierId,
                SupplierCode = g.Key.Code,
                SupplierName = g.Key.Name,
                TotalOrders = g.Count(),
                TotalAmountVnd = g.Sum(po => po.TotalAmountVnd)
            })
            .OrderByDescending(x => x.TotalAmountVnd)
            .ToListAsync();
    }

    // 3. Spending by Material
    public async Task<IEnumerable<SpendingByMaterialResponse>>
        GetSpendingByMaterialAsync(DateOnly? from, DateOnly? to)
    {
        var query = _context.PurchaseOrderItems
            .AsNoTracking()
            .Where(item =>
                SpendingStatuses.Contains(item.PurchaseOrder.Status));

        if (from.HasValue)
        {
            query = query.Where(
                item => item.PurchaseOrder.OrderDate >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(
                item => item.PurchaseOrder.OrderDate <= to.Value);
        }

        return await query
            .GroupBy(item => new
            {
                item.MaterialId,
                item.Material.Code,
                item.Material.Name,
                item.Material.Unit
            })
            .Select(g => new SpendingByMaterialResponse
            {
                MaterialId = g.Key.MaterialId,
                MaterialCode = g.Key.Code,
                MaterialName = g.Key.Name,
                Unit = g.Key.Unit,
                TotalQuantity = g.Sum(item => item.Quantity),
                TotalAmountVnd = g.Sum(item =>
                    (item.TotalPrice ?? 0m) *
                    item.PurchaseOrder.ExchangeRate)
            })
            .OrderByDescending(x => x.TotalAmountVnd)
            .ToListAsync();
    }

    // 4. Spending by Month

    public async Task<IEnumerable<SpendingByMonthResponse>>
        GetSpendingByMonthAsync(int year)
    {
        var query = _context.PurchaseOrders
            .AsNoTracking()
            .Where(po =>
                po.OrderDate.Year == year &&
                SpendingStatuses.Contains(po.Status));

        // Thực hiện GroupBy và tính toán tại SQL Server
        var monthlyData = await query
            .GroupBy(po => new
            {
                po.OrderDate.Year,
                po.OrderDate.Month
            })
            .Select(g => new
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                TotalOrders = g.Count(),
                TotalAmountVnd = g.Sum(po => po.TotalAmountVnd)
            })
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ToListAsync();

        // Format YearMonth sau khi dữ liệu đã được lấy về
        return monthlyData
            .Select(x => new SpendingByMonthResponse
            {
                YearMonth = $"{x.Year}-{x.Month:D2}",
                TotalOrders = x.TotalOrders,
                TotalAmountVnd = x.TotalAmountVnd
            })
            .ToList();
    }

    // 5. Top Suppliers
    public async Task<IEnumerable<TopSupplierResponse>>
        GetTopSuppliersAsync(
            int limit,
            DateOnly? from,
            DateOnly? to)
    {
        var query = _context.PurchaseOrders
            .AsNoTracking()
            .Where(po => SpendingStatuses.Contains(po.Status));

        if (from.HasValue)
            query = query.Where(po => po.OrderDate >= from.Value);

        if (to.HasValue)
            query = query.Where(po => po.OrderDate <= to.Value);

        return await query
            .GroupBy(po => new
            {
                po.SupplierId,
                po.Supplier.Code,
                po.Supplier.Name
            })
            .Select(g => new TopSupplierResponse
            {
                SupplierId = g.Key.SupplierId,
                SupplierCode = g.Key.Code,
                SupplierName = g.Key.Name,
                TotalOrders = g.Count(),
                TotalAmountVnd = g.Sum(po => po.TotalAmountVnd)
            })
            .OrderByDescending(x => x.TotalAmountVnd)
            .Take(limit)
            .ToListAsync();
    }

    // 6. Top Materials
    public async Task<IEnumerable<TopMaterialResponse>>
        GetTopMaterialsAsync(
            int limit,
            DateOnly? from,
            DateOnly? to)
    {
        var query = _context.PurchaseOrderItems
            .AsNoTracking()
            .Where(item =>
                SpendingStatuses.Contains(item.PurchaseOrder.Status));

        if (from.HasValue)
        {
            query = query.Where(
                item => item.PurchaseOrder.OrderDate >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(
                item => item.PurchaseOrder.OrderDate <= to.Value);
        }

        return await query
            .GroupBy(item => new
            {
                item.MaterialId,
                item.Material.Code,
                item.Material.Name,
                item.Material.Unit
            })
            .Select(g => new TopMaterialResponse
            {
                MaterialId = g.Key.MaterialId,
                MaterialCode = g.Key.Code,
                MaterialName = g.Key.Name,
                Unit = g.Key.Unit,
                TotalQuantity = g.Sum(item => item.Quantity),
                TotalAmountVnd = g.Sum(item =>
                    (item.TotalPrice ?? 0m) *
                    item.PurchaseOrder.ExchangeRate)
            })
            .OrderByDescending(x => x.TotalAmountVnd)
            .Take(limit)
            .ToListAsync();
    }

    // 7. PO Cycle Time
    public async Task<PoCycleTimeResponse> GetPoCycleTimeAsync(
        DateOnly from,
        DateOnly to)
    {
            var completedOrders = await _context.PurchaseOrders
            .AsNoTracking()
            .Where(po =>
                po.OrderDate >= from &&
                po.OrderDate <= to)
            .Select(po => new
            {
                po.Id,
                po.OrderDate,

                FinalReceiptDate = po.GoodsReceipts
                    .Where(grn => grn.Status == "StockUpdated")
                    .Select(grn => (DateOnly?)grn.ReceiptDate)
                    .Max()
            })
            .Where(x => x.FinalReceiptDate.HasValue)
            .ToListAsync();

            var cycleTimes = completedOrders
                .Select(x =>
                    x.FinalReceiptDate!.Value.DayNumber -
                    x.OrderDate.DayNumber)
                .ToList();

            return new PoCycleTimeResponse
            {
                TotalCompletedOrders = cycleTimes.Count,

                AverageCycleTimeDays = cycleTimes.Count == 0
            ? 0m
            : Math.Round((decimal)cycleTimes.Average(), 2)
            };
    }

    // 8. Low Stock
    public async Task<IEnumerable<LowStockResponse>>
        GetLowStockAsync(int? categoryId)
    {
        var query = _context.Materials
            .AsNoTracking()
            .Where(material =>
                material.IsActive &&
                material.CurrentStock < material.MinStockQty);

        if (categoryId.HasValue)
        {
            query = query.Where(
                material => material.CategoryId == categoryId.Value);
        }

        return await query
            .Select(material => new LowStockResponse
            {
                MaterialId = material.Id,
                MaterialCode = material.Code,
                MaterialName = material.Name,
                CategoryName = material.Category.Name,
                Unit = material.Unit,
                CurrentStock = material.CurrentStock,
                MinStockQty = material.MinStockQty,
                ShortageQty =
                    material.MinStockQty - material.CurrentStock
            })
            .OrderByDescending(x => x.ShortageQty)
            .ToListAsync();
    }

    // 9. Pending Deliveries
    public async Task<IEnumerable<PendingDeliveryResponse>>
        GetPendingDeliveriesAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var pendingOrders = await _context.PurchaseOrders
            .AsNoTracking()
            .Where(po =>
                (po.Status == "Ordered" ||
                 po.Status == "PartialReceived") &&
                po.ExpectedDeliveryDate < today)
            .Select(po => new
            {
                po.Id,
                po.Ponumber,
                po.SupplierId,
                SupplierName = po.Supplier.Name,
                po.Status,
                po.OrderDate,
                po.ExpectedDeliveryDate
            })
            .OrderBy(x => x.ExpectedDeliveryDate)
            .ToListAsync();

        return pendingOrders
            .Select(po => new PendingDeliveryResponse
            {
                PurchaseOrderId = po.Id,
                PONumber = po.Ponumber,
                SupplierId = po.SupplierId,
                SupplierName = po.SupplierName,
                Status = po.Status,
                OrderDate = po.OrderDate,
                ExpectedDeliveryDate = po.ExpectedDeliveryDate,
                DaysOverdue =
                    today.DayNumber - po.ExpectedDeliveryDate.DayNumber
            })
            .ToList();
    }
}
