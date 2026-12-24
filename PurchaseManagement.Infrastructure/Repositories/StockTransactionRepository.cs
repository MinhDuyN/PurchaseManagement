using Microsoft.EntityFrameworkCore;
using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Infrastructure.Data;

namespace PurchaseManagement.Infrastructure.Repositories;

public class StockTransactionRepository : IStockTransactionRepository
{
    private readonly PurchaseManagementDBContext _context;

    public StockTransactionRepository(PurchaseManagementDBContext context)
    {
        _context = context;
    }

    public void Add(StockTransaction transaction)
    {
        _context.StockTransactions.Add(transaction);
    }

    public async Task<(List<StockTransaction> Items, int TotalCount)> GetByMaterialAsync(
        int materialId, int page, int pageSize)
    {
        var query = _context.StockTransactions
            .AsNoTracking()
            .Where(x => x.MaterialId == materialId);

        var totalCount = await query.CountAsync();

        var items = await query
            .Include(x => x.GoodsReceiptItem.GoodsReceipt)
            .Include(x => x.CreatedByUser)
            .OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }
}
