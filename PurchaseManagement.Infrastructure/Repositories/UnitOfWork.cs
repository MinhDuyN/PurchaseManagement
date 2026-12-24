using Microsoft.EntityFrameworkCore.Storage;
using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Infrastructure.Data;

namespace PurchaseManagement.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly PurchaseManagementDBContext _context;
    private IDbContextTransaction? _transaction;
    public IUserRepository Users { get; }
    public IRefreshTokenRepository RefreshTokens { get; }


    public ISupplierRepository Suppliers { get; }

    public IMaterialRepository Materials { get; }

    public IPurchaseOrderRepository PurchaseOrders { get; }

    public IQuotationRepository Quotations { get; }
    public IGoodsReceiptRepository GoodsReceipts { get; }

    public IDocumentNumberRepository DocumentNumbers { get; }

    public IStatusHistoryRepository StatusHistories { get; }

    public IStockTransactionRepository StockTransactions { get; }

    public UnitOfWork(PurchaseManagementDBContext context)
    {
        _context = context;

        Users = new UserRepository(context);

        RefreshTokens = new RefreshTokenRepository(context);

        Suppliers = new SupplierRepository(context);

        Materials = new MaterialRepository(context);

        PurchaseOrders = new PurchaseOrderRepository(context);

        Quotations = new QuotationRepository(context);

        GoodsReceipts = new GoodsReceiptRepository(context);
        DocumentNumbers = new DocumentNumberRepository(context);
        StatusHistories = new StatusHistoryRepository(context);
        StockTransactions = new StockTransactionRepository(context);
    }


    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public async Task BeginTransactionAsync()
    {
        _transaction =
            await _context.Database.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.CommitAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action)
    {
        await BeginTransactionAsync();

        try
        {
            var result = await action();

            await CommitTransactionAsync();

            return result;
        }
        catch
        {
            await RollbackTransactionAsync();
            throw;
        }
    }
}
