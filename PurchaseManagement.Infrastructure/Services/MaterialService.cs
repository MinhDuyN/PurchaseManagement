using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Core.Interfaces;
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
            if (request.Page < 1)
                request.Page = 1;

            if (request.PageSize < 1)
                request.PageSize = 20;

            if (request.PageSize > 100)
                request.PageSize = 100;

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

            var code = await GenerateMaterialCodeAsync(category.Code);

            var material = new Material
            {
                Code = code,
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

            await _unitOfWork.Materials.AddAsync(material);
            await _unitOfWork.SaveChangesAsync();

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

        private async Task<string> GenerateMaterialCodeAsync(string categoryCode)
        {
            var lastCode =
                await _unitOfWork.Materials
                    .GetLastCodeByCategoryAsync(categoryCode);

            var nextSequence = 1;

            if (!string.IsNullOrWhiteSpace(lastCode))
            {
                var parts = lastCode.Split('-');

                if (parts.Length == 3 &&
                    int.TryParse(parts[2], out var currentSequence))
                {
                    nextSequence = currentSequence + 1;
                }
            }

            return $"MAT-{categoryCode}-{nextSequence:D3}";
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
