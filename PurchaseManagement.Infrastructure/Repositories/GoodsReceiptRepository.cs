using Microsoft.EntityFrameworkCore;
using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Infrastructure.Repositories;

public class GoodsReceiptRepository: Repository<GoodsReceipt>,IGoodsReceiptRepository
{
    public GoodsReceiptRepository(PurchaseManagementDBContext context)
        : base(context)
    {
    }

    public async Task<(List<GoodsReceipt> Items, int TotalCount)> GetFilteredListAsync(
        int? purchaseOrderId,
        string? status,
        DateOnly? fromDate,
        DateOnly? toDateExclusive,
        int page,
        int pageSize)
    {
        IQueryable<GoodsReceipt> query = _context.GoodsReceipts
            .AsNoTracking()
            .Include(gr => gr.PurchaseOrder)
                .ThenInclude(po => po.Supplier)
             .Include(gr => gr.ReceivedByUser);

        if (purchaseOrderId.HasValue)
        {
            query = query.Where(
                gr => gr.PurchaseOrderId == purchaseOrderId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(gr => gr.Status == status);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(
                gr => gr.ReceiptDate >= fromDate.Value);
        }

        if (toDateExclusive.HasValue)
        {
            query = query.Where(
                gr => gr.ReceiptDate < toDateExclusive.Value);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(gr => gr.ReceiptDate)
            .ThenByDescending(gr => gr.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<GoodsReceipt?> GetWithDetailsByIdAsync(int id)
    {
        return await _context.GoodsReceipts
            .AsNoTracking()
            .AsSplitQuery()
            .Include(gr => gr.PurchaseOrder)
                .ThenInclude(po => po.Supplier)
            .Include(gr => gr.ReceivedByUser)
            .Include(gr => gr.GoodsReceiptItems)
                .ThenInclude(item => item.Material)
            .Include(gr => gr.GoodsReceiptItems)
                .ThenInclude(item => item.Qcresult)
            .FirstOrDefaultAsync(gr => gr.Id == id);
    }

    public async Task<GoodsReceipt?> GetForQCUpdateByIdAsync(int id)
    {
        return await _context.GoodsReceipts
            .AsSplitQuery()
            .Include(gr => gr.PurchaseOrder)
            .Include(gr => gr.GoodsReceiptItems)
                .ThenInclude(item => item.PurchaseOrderItem)
            .Include(gr => gr.GoodsReceiptItems)
                .ThenInclude(item => item.Qcresult)
            .FirstOrDefaultAsync(gr => gr.Id == id);
    }

    public async Task<GoodsReceipt?> GetForStockUpdateByIdAsync(int id)
    {
        return await _context.GoodsReceipts
            .AsSplitQuery()
            .Include(gr => gr.PurchaseOrder)
                .ThenInclude(po => po.PurchaseOrderItems)
            .Include(gr => gr.GoodsReceiptItems)
                .ThenInclude(item => item.Material)
            .Include(gr => gr.GoodsReceiptItems)
                .ThenInclude(item => item.PurchaseOrderItem)
            .Include(gr => gr.GoodsReceiptItems)
                .ThenInclude(item => item.Qcresult)
            .FirstOrDefaultAsync(gr => gr.Id == id);
    }

    public async Task<List<GoodsReceipt>> GetPendingQCAsync()
    {
        return await _context.GoodsReceipts
            .AsNoTracking()
            .Where(gr =>
                gr.Status == "Pending" ||
                gr.Status == "QCInProgress")
            .Include(gr => gr.PurchaseOrder)
                .ThenInclude(po => po.Supplier)
            .Include(gr => gr.ReceivedByUser)
            .OrderBy(gr => gr.ReceiptDate)
            .ThenBy(gr => gr.Id)
            .ToListAsync();
    }
    public async Task<decimal> GetOutstandingReceivedQtyAsync(
    int purchaseOrderItemId)
    {
        // Chưa QC thì giữ chỗ cả lượng nhận; đã QC thì chỉ giữ lượng được nhập kho.
        return await _context.GoodsReceiptItems
            .Where(item =>
                item.PurchaseOrderItemId == purchaseOrderItemId &&
                (
                    item.GoodsReceipt.Status == "Pending" ||
                    item.GoodsReceipt.Status == "QCInProgress" ||
                    item.GoodsReceipt.Status == "QCPassed"
                ))
            .SumAsync(item => item.GoodsReceipt.Status == "QCPassed"
                ? (decimal?)item.Qcresult.AcceptedQty
                : item.ReceivedQty) ?? 0m;
    }
}
