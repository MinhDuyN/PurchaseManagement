using Microsoft.EntityFrameworkCore;
using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace PurchaseManagement.Infrastructure.Repositories
{
    public class QuotationRepository
        : Repository<Quotation>,
          IQuotationRepository
    {
        public QuotationRepository(PurchaseManagementDBContext context)
            : base(context)
        {
        }

        public async Task<string?> GetLastQuotationNumberAsync(string prefix)
        {
            return await _context.Quotations
                .Where(q => q.QuotationNumber.StartsWith(prefix))
                .OrderByDescending(q => q.QuotationNumber)
                .Select(q => q.QuotationNumber)
                .FirstOrDefaultAsync();
        }

        public async Task<List<Quotation>> GetFilteredWithDetailsAsync(
        string? status,
        int? supplierId,
        DateTime? fromDate,
        DateTime? toDateExclusive)
        {
            IQueryable<Quotation> query = _context.Quotations
                .AsNoTracking()
                .Include(q => q.Supplier)
                .Include(q => q.QuotationItems)
                    .ThenInclude(item => item.Material);

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(q => q.Status == status);
            }

            if (supplierId.HasValue)
            {
                query = query.Where(q => q.SupplierId == supplierId.Value);
            }

            if (fromDate.HasValue)
            {
                query = query.Where(q => q.CreatedDate >= fromDate.Value);
            }

            if (toDateExclusive.HasValue)
            {
                query = query.Where(q => q.CreatedDate < toDateExclusive.Value);
            }

            return await query
                .OrderByDescending(q => q.CreatedDate)
                .ToListAsync();
        }

        public async Task<Quotation?> GetWithDetailsByIdAsync(int id)
        {
            return await _context.Quotations
                .AsNoTracking()
                .Include(q => q.Supplier)
                .Include(q => q.QuotationItems)
                    .ThenInclude(item => item.Material)
                .FirstOrDefaultAsync(q => q.Id == id);
        }

        public async Task<List<Quotation>> GetForCompareAsync(int materialId,DateTime? from,DateTime? to)
        {
            IQueryable<Quotation> query = _context.Quotations
                .AsNoTracking()
                .Include(q => q.Supplier)
                .Include(q => q.QuotationItems)
                    .ThenInclude(item => item.Material)
                .Where(q => q.QuotationItems
                    .Any(item => item.MaterialId == materialId));

            if (from.HasValue)
            {
                query = query.Where(q => q.CreatedDate >= from.Value);
            }

            if (to.HasValue)
            {
                query = query.Where(q => q.CreatedDate < to.Value);
            }

            return await query
                .OrderByDescending(q => q.CreatedDate)
                .ToListAsync();
        }

        public async Task<Quotation?> GetWithDetailsByIdForUpdateAsync(int id)
        {
            return await _context.Quotations
                .Include(q => q.QuotationItems)
                    .ThenInclude(item => item.Material)
                .FirstOrDefaultAsync(q => q.Id == id);
        }
    }
}
