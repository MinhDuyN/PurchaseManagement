namespace PurchaseManagement.Core.Interfaces;

public interface IDocumentNumberRepository
{
    /// <summary>
    /// Cấp số tiếp theo cho tiền tố. Phải gọi bên trong transaction của chứng từ:
    /// bộ đếm bị khóa tới khi commit, nên các request đồng thời không trùng số.
    /// </summary>
    Task<string> NextAsync(string prefix, int digits);
}
