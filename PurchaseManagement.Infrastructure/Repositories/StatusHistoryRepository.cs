using Microsoft.EntityFrameworkCore;
using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Infrastructure.Data;

namespace PurchaseManagement.Infrastructure.Repositories;

public class StatusHistoryRepository : IStatusHistoryRepository
{
    private readonly PurchaseManagementDBContext _context;

    public StatusHistoryRepository(PurchaseManagementDBContext context)
    {
        _context = context;
    }

    public void Add(
        string documentType,
        int documentId,
        string? fromStatus,
        string toStatus,
        int? userId,
        string? reason = null)
    {
        _context.DocumentStatusHistories.Add(new DocumentStatusHistory
        {
            DocumentType = documentType,
            DocumentId = documentId,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            ChangedByUserId = userId,
            Reason = reason,
            ChangedDate = DateTime.UtcNow
        });
    }

    public Task<List<DocumentStatusHistory>> GetAsync(string documentType, int documentId)
    {
        return _context.DocumentStatusHistories
            .AsNoTracking()
            .Include(x => x.ChangedByUser)
            .Where(x => x.DocumentType == documentType && x.DocumentId == documentId)
            .OrderBy(x => x.Id)
            .ToListAsync();
    }

    public Task<int?> GetLastActorAsync(string documentType, int documentId, string toStatus)
    {
        return _context.DocumentStatusHistories
            .Where(x =>
                x.DocumentType == documentType &&
                x.DocumentId == documentId &&
                x.ToStatus == toStatus)
            .OrderByDescending(x => x.Id)
            .Select(x => x.ChangedByUserId)
            .FirstOrDefaultAsync();
    }
}
