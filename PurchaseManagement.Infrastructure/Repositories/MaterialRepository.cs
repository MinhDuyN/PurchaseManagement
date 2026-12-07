using Microsoft.EntityFrameworkCore;
using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Infrastructure.Data;

namespace PurchaseManagement.Infrastructure.Repositories;

public class MaterialRepository
    : Repository<Material>,
      IMaterialRepository
{

    public MaterialRepository(PurchaseManagementDBContext context)
    : base(context)
    {
    }

    public async Task<(IEnumerable<Material> Items, int TotalCount)>GetFilteredAsync(string? keyword,int? categoryId,bool? lowStock,int page,int pageSize,string sortBy,string sortDirection)
    {
        IQueryable<Material> query =_context.Materials
                .AsNoTracking()
                .Include(x => x.Category);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            keyword = keyword.Trim();

            query = query.Where(x =>
                x.Code.Contains(keyword) ||
                x.Name.Contains(keyword));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x =>
                x.CategoryId == categoryId.Value);
        }

        if (lowStock == true)
        {
            query = query.Where(x =>
                x.CurrentStock < x.MinStockQty);
        }

        var totalCount = await query.CountAsync();

        query = sortBy.ToLower() switch
        {
            "name" => sortDirection.ToLower() == "desc"
                ? query.OrderByDescending(x => x.Name)
                : query.OrderBy(x => x.Name),

            "currentstock" => sortDirection.ToLower() == "desc"
                ? query.OrderByDescending(x => x.CurrentStock)
                : query.OrderBy(x => x.CurrentStock),

            "minstockqty" => sortDirection.ToLower() == "desc"
                ? query.OrderByDescending(x => x.MinStockQty)
                : query.OrderBy(x => x.MinStockQty),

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

    public async Task<Material?> GetDetailByIdAsync(int id)
    {
        return await _context.Materials
            .AsNoTracking()
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<MaterialCategory?> GetCategoryByIdAsync(int categoryId)
    {
        return await _context.MaterialCategories
            .FirstOrDefaultAsync(x => x.Id == categoryId);
    }

    public async Task<IEnumerable<MaterialCategory>>GetCategoriesAsync()
    {
        return await _context.MaterialCategories
            .AsNoTracking()
            .Include(x => x.Materials)
            .OrderBy(x => x.Code)
            .ToListAsync();
    }

    public async Task<bool> HasActivePurchaseOrderItemsAsync(
        int materialId)
    {
        return await _context.PurchaseOrderItems
            .AnyAsync(x =>
                x.MaterialId == materialId &&
                x.ReceivedQty < x.Quantity &&
                x.PurchaseOrder.Status != "Cancelled" &&
                x.PurchaseOrder.Status != "Closed");
    }

    public async Task<string?> GetLastCodeByCategoryAsync(
        string categoryCode)
    {
        var prefix = $"MAT-{categoryCode}-";

        return await _context.Materials
            .Where(x => x.Code.StartsWith(prefix))
            .OrderByDescending(x => x.Code)
            .Select(x => x.Code)
            .FirstOrDefaultAsync();
    }
}