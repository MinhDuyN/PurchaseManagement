namespace PurchaseManagement.Core.Interfaces;

public interface IUnitOfWork
{
    IUserRepository Users { get; }

    IRefreshTokenRepository RefreshTokens { get; }

    ISupplierRepository Suppliers { get; }

    IMaterialRepository Materials { get; }

    IPurchaseOrderRepository PurchaseOrders { get; }

    IQuotationRepository Quotations { get; }
    IGoodsReceiptRepository GoodsReceipts { get; }

    IDocumentNumberRepository DocumentNumbers { get; }

    IStatusHistoryRepository StatusHistories { get; }

    IStockTransactionRepository StockTransactions { get; }

    Task<int> SaveChangesAsync();

    Task BeginTransactionAsync();

    Task CommitTransactionAsync();

    Task RollbackTransactionAsync();

    /// <summary>Chạy action trong transaction; có exception thì rollback toàn bộ.</summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action);


}