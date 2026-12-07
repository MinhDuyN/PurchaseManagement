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

    Task<int> SaveChangesAsync();

    Task BeginTransactionAsync();

    Task CommitTransactionAsync();

    Task RollbackTransactionAsync();


}