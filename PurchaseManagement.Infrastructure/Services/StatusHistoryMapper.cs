using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Shared.DTOs.Common;

namespace PurchaseManagement.Infrastructure.Services;

internal static class StatusHistoryMapper
{
    public static async Task<List<StatusHistoryResponse>> GetResponsesAsync(
        this IStatusHistoryRepository repository, string documentType, int documentId)
    {
        var histories = await repository.GetAsync(documentType, documentId);

        return histories.Select(x => new StatusHistoryResponse
        {
            FromStatus = x.FromStatus,
            ToStatus = x.ToStatus,
            Reason = x.Reason,
            ChangedByUserId = x.ChangedByUserId,
            ChangedByName = x.ChangedByUser?.FullName,
            ChangedDate = DateTime.SpecifyKind(x.ChangedDate, DateTimeKind.Utc)
        }).ToList();
    }
}
