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
    private readonly PurchaseManagementDBContext _context;

    public PurchaseOrderRepository(
        PurchaseManagementDBContext context)
        : base(context)
    {
        _context = context;
    }

    public async Task<string?> GetLastPONumberAsync(string prefix)
    {
        return await _context.PurchaseOrders
            .Where(po => po.Ponumber.StartsWith(prefix))
            .OrderByDescending(po => po.Ponumber)
            .Select(po => po.Ponumber)
            .FirstOrDefaultAsync();
    }

    //public async Task<List<PurchaseOrder>> GetFilteredWithDetailsAsync(
    //    List<string>? statuses,
    //    int? supplierId,
    //    DateOnly? fromDate,
    //    DateOnly? toDateExclusive)
    //{
    //    IQueryable<PurchaseOrder> query = _context.PurchaseOrders
    //        .AsNoTracking()
    //        .Include(po => po.Supplier);

    //    if (statuses != null && statuses.Count > 0)
    //    {
    //        query = query.Where(po => statuses.Contains(po.Status));
    //    }

    //    if (supplierId.HasValue)
    //    {
    //        query = query.Where(po => po.SupplierId == supplierId.Value);
    //    }

    //    if (fromDate.HasValue)
    //    {
    //        query = query.Where(po => po.OrderDate >= fromDate.Value);
    //    }

    //    if (toDateExclusive.HasValue)
    //    {
    //        query = query.Where(po => po.OrderDate < toDateExclusive.Value);
    //    }

    //    return await query
    //        .OrderByDescending(po => po.OrderDate)
    //        .ThenByDescending(po => po.Id)
    //        .ToListAsync();
    //}

    public async Task<List<PurchaseOrderListResponse>> GetFilteredListAsync(
    List<string>? statuses,
    int? supplierId,
    DateOnly? fromDate,
    DateOnly? toDateExclusive)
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

        return await query
            .OrderByDescending(po => po.OrderDate)
            .ThenByDescending(po => po.Id)
            .Select(po => new PurchaseOrderListResponse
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
            })
            .ToListAsync();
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
