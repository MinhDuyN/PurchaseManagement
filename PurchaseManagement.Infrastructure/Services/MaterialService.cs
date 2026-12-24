using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Shared.DTOs.Common;
using PurchaseManagement.Shared.DTOs.Material;
using PurchaseManagement.Shared.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Infrastructure.Services
{
    public class MaterialService : IMaterialService
    {
        private readonly IUnitOfWork _unitOfWork;

        public MaterialService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<(IEnumerable<MaterialResponse> Items, int TotalCount)>GetAllAsync(MaterialFilterRequest request)
        {
            request.Normalize();

            if (request.SortDirection != "asc" &&
                request.SortDirection != "desc")
            {
                request.SortDirection = "asc";
            }

            var result = await _unitOfWork.Materials.GetFilteredAsync(
                request.Keyword,
                request.CategoryId,
                request.LowStock,
                request.Page,
                request.PageSize,
                request.SortBy,
                request.SortDirection);

            var items = result.Items.Select(MapToResponse);

            return (items, result.TotalCount);
        }

        public async Task<MaterialResponse> GetByIdAsync(int id)
        {
            var material = await _unitOfWork.Materials.GetDetailByIdAsync(id);

            if (material == null)
            {
                throw new NotFoundException(
                    "Material not found.",
                    "MATERIAL_NOT_FOUND");
            }

            return MapToResponse(material);
        }

        public async Task<MaterialResponse> CreateAsync(CreateMaterialRequest request)
        {
            var category =await _unitOfWork.Materials.GetCategoryByIdAsync(request.CategoryId);

            if (category == null || !category.IsActive)
            {
                throw new NotFoundException(
                    "Material category not found or inactive.",
                    "MATERIAL_CATEGORY_NOT_FOUND");
            }

            var material = new Material
            {
                Name = request.Name,
                CategoryId = request.CategoryId,
                Unit = request.Unit,
                Description = request.Description,
                MinStockQty = request.MinStockQty,

                // CurrentStock chỉ được update bởi GRN update-stock.
                CurrentStock = 0,

                IsActive = true,
                CreatedDate = DateTime.UtcNow
            };

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                material.Code = await _unitOfWork.DocumentNumbers
                    .NextAsync($"MAT-{category.Code}-", 3);

                await _unitOfWork.Materials.AddAsync(material);

                return await _unitOfWork.SaveChangesAsync();
            });

            material.Category = category;

            return MapToResponse(material);
        }

        public async Task UpdateAsync(int id,UpdateMaterialRequest request)
        {
            var material = await _unitOfWork.Materials.GetByIdAsync(id);

            if (material == null)
            {
                throw new NotFoundException(
                    "Material not found.",
                    "MATERIAL_NOT_FOUND");
            }

            var category = await _unitOfWork.Materials.GetCategoryByIdAsync(request.CategoryId);

            if (category == null || !category.IsActive)
            {
                throw new NotFoundException(
                    "Material category not found or inactive.",
                    "MATERIAL_CATEGORY_NOT_FOUND");
            }

            material.Name = request.Name;
            material.CategoryId = request.CategoryId;
            material.Unit = request.Unit;
            material.Description = request.Description;
            material.MinStockQty = request.MinStockQty;
            material.UpdatedDate = DateTime.UtcNow;

            _unitOfWork.Materials.Update(material);

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var material = await _unitOfWork.Materials.GetByIdAsync(id);

            if (material == null)
            {
                throw new NotFoundException(
                    "Material not found.",
                    "MATERIAL_NOT_FOUND");
            }

            var hasActivePOItem = await _unitOfWork.Materials.HasActivePurchaseOrderItemsAsync(id);

            if (hasActivePOItem)
            {
                throw new ConflictException(
                    "Material has active purchase order items.",
                    "MATERIAL_HAS_ACTIVE_PO_ITEM");
            }

            material.IsActive = false;
            material.UpdatedDate = DateTime.UtcNow;

            _unitOfWork.Materials.Update(material);

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<IEnumerable<MaterialCategoryResponse>>GetCategoriesAsync()
        {
            var categories = await _unitOfWork.Materials.GetCategoriesAsync();

            return categories.Select(x =>
                new MaterialCategoryResponse
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    IsActive = x.IsActive,
                    MaterialCount = x.Materials.Count(m => m.IsActive)
                });
        }

        public async Task<PagedResponse<StockTransactionResponse>> GetStockTransactionsAsync(
            int id, PagedRequest request)
        {
            if (!await _unitOfWork.Materials.ExistsAsync(x => x.Id == id))
            {
                throw new NotFoundException(
                    "Material not found.",
                    "MATERIAL_NOT_FOUND");
            }

            request.Normalize();

            var (items, totalCount) = await _unitOfWork.StockTransactions
                .GetByMaterialAsync(id, request.Page, request.PageSize);

            return new PagedResponse<StockTransactionResponse>(
                items.Select(x => new StockTransactionResponse
                {
                    Id = x.Id,
                    TransactionType = x.TransactionType,
                    Quantity = x.Quantity,
                    BalanceAfter = x.BalanceAfter,
                    GoodsReceiptId = x.GoodsReceiptItem?.GoodsReceiptId,
                    GRNNumber = x.GoodsReceiptItem?.GoodsReceipt?.Grnnumber,
                    CreatedByName = x.CreatedByUser?.FullName,
                    CreatedDate = DateTime.SpecifyKind(x.CreatedDate, DateTimeKind.Utc),
                    Notes = x.Notes
                }),
                totalCount,
                request);
        }

        private static MaterialResponse MapToResponse(Material material)
        {
            return new MaterialResponse
            {
                Id = material.Id,
                Code = material.Code,
                Name = material.Name,

                CategoryId = material.CategoryId,
                CategoryCode = material.Category?.Code ?? string.Empty,
                CategoryName = material.Category?.Name ?? string.Empty,

                Unit = material.Unit,
                Description = material.Description,

                MinStockQty = material.MinStockQty,
                CurrentStock = material.CurrentStock,

                IsActive = material.IsActive,

                IsLowStock =
                    material.CurrentStock < material.MinStockQty,

                CreatedDate = material.CreatedDate,
                UpdatedDate = material.UpdatedDate
            };
        }
    }
}
