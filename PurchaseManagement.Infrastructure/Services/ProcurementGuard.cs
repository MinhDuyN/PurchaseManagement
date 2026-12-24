using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Shared.Exceptions;

namespace PurchaseManagement.Infrastructure.Services;

/// <summary>Kiểm tra nhà cung cấp và vật tư, dùng chung cho báo giá, tạo PO và convert.</summary>
public static class ProcurementGuard
{
    public static async Task<Supplier> GetUsableSupplierAsync(
        IUnitOfWork unitOfWork, int supplierId)
    {
        var supplier = await unitOfWork.Suppliers.GetByIdAsync(supplierId);

        if (supplier == null)
        {
            throw new NotFoundException(
                "Supplier not found.",
                "SUPPLIER_NOT_FOUND");
        }

        if (supplier.Status == "Blacklisted")
        {
            throw new ConflictException(
                "Supplier is blacklisted.",
                "SUPPLIER_BLACKLISTED");
        }

        if (!supplier.IsActive || supplier.Status == "Inactive")
        {
            throw new ConflictException(
                "Supplier is inactive.",
                "SUPPLIER_INACTIVE");
        }

        return supplier;
    }

    public static async Task EnsureMaterialsActiveAsync(
        IUnitOfWork unitOfWork, IEnumerable<int> materialIds)
    {
        var ids = materialIds.Distinct().ToList();

        var materials = (await unitOfWork.Materials.FindAsync(x => ids.Contains(x.Id)))
            .ToDictionary(x => x.Id);

        foreach (var id in ids)
        {
            if (!materials.TryGetValue(id, out var material))
            {
                throw new NotFoundException(
                    $"Material with id {id} not found.",
                    "MATERIAL_NOT_FOUND");
            }

            if (!material.IsActive)
            {
                throw new ConflictException(
                    $"Material {material.Code} is inactive.",
                    "MATERIAL_INACTIVE");
            }
        }
    }
}
