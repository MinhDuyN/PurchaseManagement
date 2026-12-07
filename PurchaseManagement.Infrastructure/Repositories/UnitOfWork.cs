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


}