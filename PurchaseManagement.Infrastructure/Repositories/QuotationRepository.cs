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

        /// <summary>
        /// Chuyển báo giá quá hạn sang Expired và ghi lịch sử bằng một lệnh SQL,
        /// nên request đọc không ghi đè lên vật tư hay nhà cung cấp.
        /// </summary>
        public async Task ExpireOverdueAsync(DateOnly today)
        {
            await _context.Database.ExecuteSqlAsync($"""
                SET NOCOUNT ON;
                SET XACT_ABORT ON;
                DECLARE @expired TABLE (Id INT, OldStatus NVARCHAR(30));

                BEGIN TRANSACTION;

                UPDATE Quotations
                SET Status = 'Expired', UpdatedDate = {DateTime.Now}
                OUTPUT inserted.Id, deleted.Status INTO @expired
                WHERE ValidUntilDate < {today}
                  AND Status IN ('Draft', 'Sent', 'QuoteReceived', 'Approved');

                INSERT INTO DocumentStatusHistories
                    (DocumentType, DocumentId, FromStatus, ToStatus, Reason)
                SELECT 'Quotation', Id, OldStatus, 'Expired', N'Quá hạn hiệu lực'
                FROM @expired;

                COMMIT TRANSACTION;
                """);
        }

        public async Task<(List<Quotation> Items, int TotalCount)> GetFilteredWithDetailsAsync(
        string? status,
        int? supplierId,
        DateTime? fromDate,
        DateTime? toDateExclusive,
        int page,
        int pageSize)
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

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(q => q.CreatedDate)
                .ThenByDescending(q => q.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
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
