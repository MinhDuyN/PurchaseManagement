using Microsoft.EntityFrameworkCore;
using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Infrastructure.Data;
using PurchaseManagement.Shared.DTOs.PurchaseOrder;
namespace PurchaseManagement.Infrastructure.Repositories;
public class PurchaseOrderRepository
    : Repository<PurchaseOrder>,
      IPurchaseOrderRepository
{
    public PurchaseOrderRepository(
        PurchaseManagementDBContext context)
        : base(context)
    {
    }

    public async Task<(List<PurchaseOrderListResponse> Items, int TotalCount)> GetFilteredListAsync(
        List<string>? statuses,
        int? supplierId,
        DateOnly? fromDate,
        DateOnly? toDateExclusive,
        int page,
        int pageSize)
    {
        IQueryable<PurchaseOrder> query = _context.PurchaseOrders
            .AsNoTracking();

        if (statuses != null && statuses.Count > 0)
        {
            query = query.Where(po => statuses.Contains(po.Status));
        }

        if (supplierId.HasValue)
        {
            query = query.Where(po => po.SupplierId == supplierId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(po => po.OrderDate >= fromDate.Value);
        }

        if (toDateExclusive.HasValue)
        {
            query = query.Where(po => po.OrderDate < toDateExclusive.Value);
        }

        var totalCount = await query.CountAsync();

        var items = await ToListResponse(query
                .OrderByDescending(po => po.OrderDate)
                .ThenByDescending(po => po.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize))
            .ToListAsync();

        return (items, totalCount);
    }

    public Task<List<PurchaseOrderListResponse>> GetPendingApprovalAsync()
    {
        return ToListResponse(_context.PurchaseOrders
                .AsNoTracking()
                .Where(po => po.Status == "Submitted")
                .OrderByDescending(po => po.OrderDate)
                .ThenByDescending(po => po.Id))
            .ToListAsync();
    }

    public void ReplaceItems(PurchaseOrder purchaseOrder, IEnumerable<PurchaseOrderItem> items)
    {
        _context.PurchaseOrderItems.RemoveRange(purchaseOrder.PurchaseOrderItems.ToList());

        foreach (var item in items)
        {
            item.PurchaseOrderId = purchaseOrder.Id;
            _context.PurchaseOrderItems.Add(item);
        }
    }

    private static IQueryable<PurchaseOrderListResponse> ToListResponse(
        IQueryable<PurchaseOrder> query)
    {
        return query.Select(po => new PurchaseOrderListResponse
        {
            Id = po.Id,
            PONumber = po.Ponumber,

            SupplierId = po.SupplierId,
            SupplierCode = po.Supplier.Code,
            SupplierName = po.Supplier.Name,

            Status = po.Status,
            OrderDate = po.OrderDate,
            ExpectedDeliveryDate = po.ExpectedDeliveryDate,

            Currency = po.Currency,
            TotalAmount = po.TotalAmount,
            TotalAmountVnd = po.TotalAmountVnd,

            CreatedDate = po.CreatedDate
        });
    }

    public async Task<PurchaseOrder?> GetWithDetailsByIdAsync(int id)
    {
        return await _context.PurchaseOrders
            .AsNoTracking()
            .AsSplitQuery()
            .Include(po => po.Supplier)
            .Include(po => po.PurchaseOrderItems)
                .ThenInclude(item => item.Material)
            .Include(po => po.GoodsReceipts)
            .FirstOrDefaultAsync(po => po.Id == id);
    }

    public async Task<PurchaseOrder?> GetTrackedWithDetailsByIdAsync(int id)
    {
        return await _context.PurchaseOrders
            .AsSplitQuery()
            .Include(po => po.PurchaseOrderItems)
            .Include(po => po.GoodsReceipts)
            .FirstOrDefaultAsync(po => po.Id == id);
    }
}
