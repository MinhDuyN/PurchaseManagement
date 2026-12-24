using Microsoft.EntityFrameworkCore;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Infrastructure.Data;

namespace PurchaseManagement.Infrastructure.Repositories;

public class DocumentNumberRepository : IDocumentNumberRepository
{
    private readonly PurchaseManagementDBContext _context;

    public DocumentNumberRepository(PurchaseManagementDBContext context)
    {
        _context = context;
    }

    public async Task<string> NextAsync(string prefix, int digits)
    {
        if (_context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Document numbers must be generated inside a transaction.");
        }

        // SERIALIZABLE khóa cả tiền tố chưa tồn tại, nên chứng từ đầu tiên
        // của tháng cũng không bị hai request cùng tạo.
        var numbers = await _context.Database
            .SqlQuery<int>($"""
                SET NOCOUNT ON;
                DECLARE @result TABLE (Number INT);

                UPDATE DocumentSequences WITH (UPDLOCK, SERIALIZABLE)
                SET LastNumber = LastNumber + 1
                OUTPUT inserted.LastNumber INTO @result
                WHERE Prefix = {prefix};

                IF NOT EXISTS (SELECT 1 FROM @result)
                    INSERT INTO DocumentSequences (Prefix, LastNumber)
                    OUTPUT inserted.LastNumber INTO @result
                    VALUES ({prefix}, 1);

                SELECT Number AS Value FROM @result;
                """)
            .ToListAsync();

        return prefix + numbers.Single().ToString($"D{digits}");
    }
}
